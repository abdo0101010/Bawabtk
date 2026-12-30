using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Staff.Create
{
    /// <summary>What the teacher types to add a team member. No permissions are sent here.</summary>
    public class StaffCreateRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Adds an assistant to the teacher's team. The new account starts with no access.</summary>
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class StaffCreate(IStaffService staffService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<StaffCreateRequest>.WithActionResult<StaffMemberResult>
    {
        private readonly IStaffService _staffService = staffService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.StaffRoutes.Create)]
        public override async Task<ActionResult<StaffMemberResult>> HandleAsync(StaffCreateRequest request, CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();

            var command = new CreateStaffCommand
            {
                FullName = request.FullName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Password = request.Password
            };

            return Ok(await _staffService.CreateAsync(teacherUserId, _accessGuard.CallerId, command));
        }
    }
}
