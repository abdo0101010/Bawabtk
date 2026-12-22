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
        AccountSecuritySettings settings) : IAccountSecurityService
    {
        // Same key the login endpoint signs with. It lives there as a constant today; when it
        // moves to configuration, move both places together or the tokens stop matching.
        private const string JwtKey = "this is my custom Secret key for authentication";

        private const int MinPasswordLength = 6;

        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<PasswordResetTokenEntity> _resetTokenRepo = resetTokenRepo;
        private readonly IRepository<RefreshTokenEntity> _refreshTokenRepo = refreshTokenRepo;
        private readonly AccountSecuritySettings _settings = settings;

        public async Task<PasswordResetRequestResult> RequestPasswordResetAsync(string emailOrPhone)
        {
            var identifier = (emailOrPhone ?? string.Empty).Trim();

            if (identifier.Length == 0)
                throw new ResultException("you must send an email or a phone number", (int)HttpStatusCode.BadRequest);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByEmailSpecifition(identifier));

            if (user == null)
            {
                user = await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByPhoneSpecification(identifier));
            }

            var result = new PasswordResetRequestResult
            {
                Message = "if this account exists, a reset link has been sent"
            };

            // Nothing is revealed about the account: an unknown identifier gets the same answer.
            if (user == null)
                return result;

            var rawToken = CreateToken();
            var expiresAt = DateTimeOffset.Now.AddMinutes(Math.Max(5, _settings.PasswordResetTokenMinutes));

            await _resetTokenRepo.AddAsync(new PasswordResetTokenEntity(user.Id, Hash(rawToken), expiresAt, user._UserId));

            result.Sent = true;
            result.ExpiresAt = expiresAt;

            // No email sender in the project yet: hand the token back so it can be tested.
            // Replace this with the email send, and turn ReturnPasswordResetTokenInResponse off.
            if (_settings.ReturnPasswordResetTokenInResponse)
                result.ResetToken = rawToken;

            return result;
        }

        public async Task ConfirmPasswordResetAsync(string resetToken, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(resetToken))
                throw new ResultException("the reset token is required", (int)HttpStatusCode.BadRequest);

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < MinPasswordLength)
                throw new ResultException($"the new password must be at least {MinPasswordLength} characters", (int)HttpStatusCode.BadRequest);

            var stored = await _resetTokenRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadPasswordResetTokenByHashSpecification(Hash(resetToken.Trim())));

            if (stored == null || stored.UsedAt != null || stored.ExpiresAt <= DateTimeOffset.Now)
                throw new ResultException("the reset token is invalid or expired", (int)HttpStatusCode.BadRequest);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdWithProfilesSpecification(stored.UserId));

            if (user == null)
                throw new ResultException("the account is not found", (int)HttpStatusCode.NotFound);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.ModifiedOn = DateTimeOffset.Now;
            user.ModifiedBy = user._UserId;
            await _userRepo.UpdateAsync(user);

            stored.UsedAt = DateTimeOffset.Now;
            stored.ModifiedOn = DateTimeOffset.Now;
            stored.ModifiedBy = user._UserId;
            await _resetTokenRepo.UpdateAsync(stored);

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

            var accessExpiresAt = DateTimeOffset.Now.AddDays(Math.Max(1, _settings.AccessTokenDays));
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
