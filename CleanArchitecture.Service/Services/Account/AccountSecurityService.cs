using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CleanArchitecture.Core.Entites.Users;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Security;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using Microsoft.IdentityModel.Tokens;
using PasswordResetTokenEntity = CleanArchitecture.Core.Entites.Users.PasswordResetToken;
using RefreshTokenEntity = CleanArchitecture.Core.Entites.Users.RefreshToken;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Services.Account
{
    /// <summary>
    /// Password reset and refresh tokens. The login endpoint keeps its own token issuing; this
    /// service issues the refresh token right after login (POST /User/Token/Issue) and renews
    /// the access token later, so nothing in the login files has to change.
    /// </summary>
    public class AccountSecurityService(
        IRepository<UserEntity> userRepo,
        IRepository<PasswordResetTokenEntity> resetTokenRepo,
        IRepository<RefreshTokenEntity> refreshTokenRepo,
        IResetCodeSender codeSender,
        AccountSecuritySettings settings) : IAccountSecurityService
    {
        // Same key the login endpoint signs with: one source, so the two can never drift apart.
        private static string JwtKey => JwtKeyProvider.Value;

        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<PasswordResetTokenEntity> _resetTokenRepo = resetTokenRepo;
        private readonly IRepository<RefreshTokenEntity> _refreshTokenRepo = refreshTokenRepo;
        private readonly IResetCodeSender _codeSender = codeSender;
        private readonly AccountSecuritySettings _settings = settings;

        // One answer for a known and an unknown account, so nobody can probe which numbers are registered.
        private const string GenericResetAnswer = "لو الحساب موجود، هيوصلك كود على الإيميل أو واتساب";

        // How long a reset request waits for the delivery channel before answering anyway.
        private static readonly TimeSpan DeliveryHeadStart = TimeSpan.FromSeconds(3);

        // One answer for a wrong code, an expired code and a burnt code.
        private const string InvalidCodeAnswer = "الكود غلط أو انتهت مدته، اطلب كود جديد";

        public async Task<PasswordResetRequestResult> RequestPasswordResetAsync(string emailOrPhone)
        {
            var identifier = (emailOrPhone ?? string.Empty).Trim();

            if (identifier.Length == 0)
                throw new ResultException("لازم تكتب البريد الإلكتروني أو رقم الموبايل", (int)HttpStatusCode.BadRequest);

            var answer = new PasswordResetRequestResult { Message = GenericResetAnswer };

            var user = await FindUserAsync(identifier);

            // Nothing is revealed about the account: an unknown identifier gets the same answer.
            if (user == null)
                return answer;

            var now = DateTimeOffset.Now;
            var recent = await _resetTokenRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadResetTokensByUserSpecification(user.Id));

            // Two codes a minute apart are almost always a double tap or a reload, and the hourly
            // cap is what stops someone using the endpoint to spam a phone number.
            var cooldown = Math.Max(10, _settings.PasswordResetRequestCooldownSeconds);
            if (recent.Any(t => t.CreatedOn > now.AddSeconds(-cooldown)))
                return answer;

            if (recent.Count(t => t.CreatedOn > now.AddHours(-1)) >= Math.Max(1, _settings.PasswordResetRequestsPerHour))
                return answer;

            var code = CreateCode();
            var expiresAt = now.AddMinutes(Math.Max(5, _settings.PasswordResetCodeMinutes));

            await _resetTokenRepo.AddAsync(new PasswordResetTokenEntity(user.Id, Hash(code), expiresAt, user._UserId));

            // The code leaves this process only towards the mailbox or the WhatsApp webhook.
            // The caller must not wait on a slow or unreachable webhook: the answer is the same
            // sentence either way, so the send is given a short head start and then left to finish.
            var sending = _codeSender.SendAsync(user.Email, user.PhoneNumber, user.FullName, code);

            var finished = await Task.WhenAny(sending, Task.Delay(DeliveryHeadStart));

            if (finished == sending && sending.IsCompletedSuccessfully)
                answer.Sent = sending.Result.Sent;
            else
                _ = sending.ContinueWith(t => _ = t.Exception, TaskScheduler.Default);

            return answer;
        }

        public async Task ConfirmPasswordResetAsync(string emailOrPhone, string code, string newPassword)
        {
            var identifier = (emailOrPhone ?? string.Empty).Trim();
            var submitted = (code ?? string.Empty).Trim();

            if (identifier.Length == 0 || submitted.Length == 0)
                throw new ResultException(InvalidCodeAnswer, (int)HttpStatusCode.BadRequest);

            var user = await FindUserAsync(identifier);

            if (user == null)
                throw new ResultException(InvalidCodeAnswer, (int)HttpStatusCode.BadRequest);

            var now = DateTimeOffset.Now;
            var tokens = await _resetTokenRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadResetTokensByUserSpecification(user.Id));

            var stored = tokens.FirstOrDefault(t => t.UsedAt == null && t.ExpiresAt > now);

            if (stored == null)
                throw new ResultException(InvalidCodeAnswer, (int)HttpStatusCode.BadRequest);

            var maxAttempts = Math.Max(1, _settings.PasswordResetMaxAttempts);

            if (stored.AttemptCount >= maxAttempts)
            {
                await BurnAsync(stored, user);
                throw new ResultException(InvalidCodeAnswer, (int)HttpStatusCode.BadRequest);
            }

            if (!CodeMatches(submitted, stored.TokenHash))
            {
                stored.AttemptCount++;
                if (stored.AttemptCount >= maxAttempts)
                    stored.UsedAt = now;

                stored.ModifiedOn = now;
                stored.ModifiedBy = user._UserId;
                await _resetTokenRepo.UpdateAsync(stored);

                throw new ResultException(InvalidCodeAnswer, (int)HttpStatusCode.BadRequest);
            }

            PasswordPolicy.Ensure(newPassword);

            if (LooksLikePhoneNumber(newPassword, user.PhoneNumber))
                throw new ResultException("كلمة السر الجديدة لازم تكون غير رقم الموبايل", (int)HttpStatusCode.BadRequest);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.ModifiedOn = now;
            user.ModifiedBy = user._UserId;
            await _userRepo.UpdateAsync(user);

            await BurnAsync(stored, user);

            // A password change ends every session that was opened with the old password.
            await RevokeAllAsync(user.Id, user._UserId);
        }

        public async Task<TokenPairResult> IssueRefreshTokenAsync(Guid callerUserGuid, string? createdByIp)
        {
            if (callerUserGuid == Guid.Empty)
                throw new ResultException("the caller is not known", (int)HttpStatusCode.Unauthorized);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(callerUserGuid));

            if (user == null)
                throw new ResultException("the account is not found", (int)HttpStatusCode.NotFound);

            return await CreatePairAsync(user, createdByIp);
        }

        public async Task<TokenPairResult> RefreshAsync(string refreshToken, string? createdByIp)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new ResultException("the refresh token is required", (int)HttpStatusCode.BadRequest);

            var stored = await _refreshTokenRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadRefreshTokenByHashSpecification(Hash(refreshToken.Trim())));

            if (stored == null || stored.RevokedAt != null || stored.ExpiresAt <= DateTimeOffset.Now)
                throw new ResultException("the refresh token is invalid or expired", (int)HttpStatusCode.Unauthorized);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdWithProfilesSpecification(stored.UserId));

            if (user == null)
                throw new ResultException("the account is not found", (int)HttpStatusCode.NotFound);

            // Rotation: the token that was just used can never be used again.
            stored.RevokedAt = DateTimeOffset.Now;
            stored.ModifiedOn = DateTimeOffset.Now;
            stored.ModifiedBy = user._UserId;
            await _refreshTokenRepo.UpdateAsync(stored);

            return await CreatePairAsync(user, createdByIp);
        }

        public async Task RevokeRefreshTokenAsync(Guid callerUserGuid, string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new ResultException("the refresh token is required", (int)HttpStatusCode.BadRequest);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(callerUserGuid));

            if (user == null)
                throw new ResultException("the account is not found", (int)HttpStatusCode.NotFound);

            var stored = await _refreshTokenRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadRefreshTokenByHashSpecification(Hash(refreshToken.Trim())));

            // Only the owner can revoke a token, and revoking twice is not an error.
            if (stored == null || stored.UserId != user.Id || stored.RevokedAt != null)
                return;

            stored.RevokedAt = DateTimeOffset.Now;
            stored.ModifiedOn = DateTimeOffset.Now;
            stored.ModifiedBy = user._UserId;
            await _refreshTokenRepo.UpdateAsync(stored);
        }

        private async Task<TokenPairResult> CreatePairAsync(UserEntity user, string? createdByIp)
        {
            var rawRefreshToken = CreateToken();
            var refreshExpiresAt = DateTimeOffset.Now.AddDays(Math.Max(1, _settings.RefreshTokenDays));

            await _refreshTokenRepo.AddAsync(
                new RefreshTokenEntity(user.Id, Hash(rawRefreshToken), refreshExpiresAt, user._UserId, createdByIp));

            var accessExpiresAt = DateTimeOffset.Now.AddMinutes(Math.Max(1, _settings.AccessTokenMinutes));
            var accessToken = CreateAccessToken(user, accessExpiresAt);

            return new TokenPairResult
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessExpiresAt,
                RefreshToken = rawRefreshToken,
                RefreshTokenExpiresAt = refreshExpiresAt,
                UserId = LoginIdOf(user),
                Name = user.FullName,
                Role = user.Role.ToString()
            };
        }

        private static string CreateAccessToken(UserEntity user, DateTimeOffset expiresAt)
        {
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
            var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            // The same claims the login endpoint writes: a student and a parent are identified
            // by their profile id, everyone else by the user id.
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, LoginIdOf(user).ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Role, user.Role.ToString())
            };

            if (!string.IsNullOrWhiteSpace(user.Email))
                claims.Add(new Claim(ClaimTypes.Email, user.Email));

            var token = new JwtSecurityToken(
                claims: claims,
                expires: expiresAt.UtcDateTime,
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static Guid LoginIdOf(UserEntity user)
        {
            if (user.Role == CleanArchitecture.Core.Entites.Enums.UserRole.Parent && user.ParentProfile != null)
                return user.ParentProfile._ParentProfileId;

            if (user.Role == CleanArchitecture.Core.Entites.Enums.UserRole.Student && user.StudentProfile != null)
                return user.StudentProfile._StudentProfileId;

            return user._UserId;
        }

        private async Task RevokeAllAsync(int userId, Guid modifiedBy)
        {
            var tokens = await _refreshTokenRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadActiveRefreshTokensByUserIdSpecification(userId));

            foreach (var token in tokens)
            {
                token.RevokedAt = DateTimeOffset.Now;
                token.ModifiedOn = DateTimeOffset.Now;
                token.ModifiedBy = modifiedBy;
                await _refreshTokenRepo.UpdateAsync(token);
            }
        }

        private async Task<UserEntity?> FindUserAsync(string identifier)
        {
            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByEmailSpecifition(identifier));

            if (user == null)
                user = await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByPhoneSpecification(identifier));

            return user;
        }

        private async Task BurnAsync(PasswordResetTokenEntity token, UserEntity user)
        {
            token.UsedAt = DateTimeOffset.Now;
            token.ModifiedOn = DateTimeOffset.Now;
            token.ModifiedBy = user._UserId;
            await _resetTokenRepo.UpdateAsync(token);
        }

        private static bool CodeMatches(string submitted, string storedHash)
        {
            var submittedBytes = Encoding.UTF8.GetBytes(Hash(submitted));
            var storedBytes = Encoding.UTF8.GetBytes(storedHash ?? string.Empty);

            return submittedBytes.Length == storedBytes.Length
                   && CryptographicOperations.FixedTimeEquals(submittedBytes, storedBytes);
        }

        /// <summary>01012345678, 1012345678 and +201012345678 are the same number.</summary>
        private static bool LooksLikePhoneNumber(string password, string? phoneNumber)
        {
            var candidate = DigitsOnly(password);
            var phone = DigitsOnly(phoneNumber);

            if (candidate.Length < 7 || phone.Length < 7)
                return false;

            var trimmedCandidate = candidate.TrimStart('0');
            var trimmedPhone = phone.TrimStart('0');

            return trimmedCandidate.EndsWith(trimmedPhone, StringComparison.Ordinal)
                   || trimmedPhone.EndsWith(trimmedCandidate, StringComparison.Ordinal);
        }

        private static string DigitsOnly(string? value)
            => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());

        private static string CreateCode()
            => RandomNumberGenerator.GetInt32(100000, 1000000).ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static string CreateToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private static string Hash(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
