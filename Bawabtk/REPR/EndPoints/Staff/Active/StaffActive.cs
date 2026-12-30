using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Staff.Active
{
    /// <summary>Who to switch on or off.</summary>
    public class StaffActiveRequest
    {
        public Guid UserId { get; set; }
        public bool Active { get; set; }
    }

    /// <summary>
    /// Turns an assistant's access off or back on. Off also revokes their sessions; the owner
    /// account can never be switched off.
    /// </summary>
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class StaffActive(IStaffService staffService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<StaffActiveRequest>.WithActionResult<StaffMemberResult>
    {
        private readonly IStaffService _staffService = staffService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.StaffRoutes.Active)]
        public override async Task<ActionResult<StaffMemberResult>> HandleAsync(StaffActiveRequest request, CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();

            return Ok(await _staffService.SetActiveAsync(teacherUserId, _accessGuard.CallerId, request.UserId, request.Active));
        }
    }
}
