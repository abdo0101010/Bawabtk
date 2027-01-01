using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Persistence.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace Bawabtk.REPR.EndPoints.User.Me
{
    /// <summary>Who the caller is, for any signed-in role.</summary>
    public class UserMeResponse
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public int Role { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool IsOwner { get; set; }

        /// <summary>The teacher's photo, null when he has not uploaded one.</summary>
        public string? PhotoUrl { get; set; }
    }

    /// <summary>
    /// The "who am I" call the app makes on load. Reads the signed-in user and returns the role
    /// both as its number and its name, so an admin session cannot fall back to a teacher screen.
    /// </summary>
    [Authorize]
    public class UserMe(IRepository<UserEntity> userRepo, IAccessGuard accessGuard)
        : EndpointsAsync.WithoutRequest.WithActionResult<UserMeResponse>
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpGet(Route.userRoutes.Me)]
        public override async Task<ActionResult<UserMeResponse>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var callerId = _accessGuard.CallerId;

            // A student and a parent are identified in the token by their profile id, everyone else
            // by the user id. This specification matches all three, so the call works for every role.
            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(callerId));

            if (user == null)
                return Unauthorized(new { message = "الحساب مش موجود" });

            return Ok(new UserMeResponse
            {
                UserId = user._UserId,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = (int)user.Role,
                RoleName = user.Role.ToString(),
                IsOwner = user.IsOwner,
                PhotoUrl = user.ProfilePictureUrl
            });
        }
    }
}
