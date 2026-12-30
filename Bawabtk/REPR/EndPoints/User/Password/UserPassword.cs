using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace Bawabtk.REPR.EndPoints.User.Password
{
    /// <summary>The current password and the one the user wants instead.</summary>
    public class UserPasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class UserPasswordResponse
    {
        public bool Changed { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Lets any signed-in user change their own password. The current password must be right,
    /// the new one must pass the product rule, and every other session is signed out.
    /// </summary>
    [Authorize]
    public class UserPassword(
        IRepository<UserEntity> userRepo,
        IRepository<CleanArchitecture.Core.Entites.Users.RefreshToken> refreshTokenRepo,
        IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<UserPasswordRequest>.WithActionResult<UserPasswordResponse>
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.Users.RefreshToken> _refreshTokenRepo = refreshTokenRepo;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.userRoutes.MyPassword)]
        public override async Task<ActionResult<UserPasswordResponse>> HandleAsync(UserPasswordRequest request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                throw new ResultException("اكتب كلمة السر الحالية والجديدة", (int)HttpStatusCode.BadRequest);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(_accessGuard.CallerId));

            if (user == null)
                throw new ResultException("الحساب مش موجود", (int)HttpStatusCode.NotFound);

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                throw new ResultException("كلمة السر الحالية مش صحيحة", (int)HttpStatusCode.BadRequest);

            CleanArchitecture.Service.Security.PasswordPolicy.Ensure(request.NewPassword);

            if (request.NewPassword.Trim() == request.CurrentPassword.Trim())
                throw new ResultException("كلمة السر الجديدة لازم تكون مختلفة عن القديمة", (int)HttpStatusCode.BadRequest);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.ModifiedBy = user._UserId;
            user.ModifiedOn = DateTimeOffset.Now;
            await _userRepo.UpdateAsync(user);

            // A changed password ends every other session of this account.
            var tokens = await _refreshTokenRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadActiveRefreshTokensByUserIdSpecification(user.Id));

            foreach (var token in tokens)
            {
                token.RevokedAt = DateTimeOffset.Now;
                token.ModifiedOn = DateTimeOffset.Now;
                token.ModifiedBy = user._UserId;
                await _refreshTokenRepo.UpdateAsync(token);
            }

            return Ok(new UserPasswordResponse { Changed = true, Message = "تم تغيير كلمة السر" });
        }
    }
}
