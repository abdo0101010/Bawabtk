using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Staff.List
{
    /// <summary>The teacher's own team: every assistant, active or not, with their permissions.</summary>
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class StaffList(IStaffService staffService, IAccessGuard accessGuard)
        : EndpointsAsync.WithoutRequest.WithActionResult<List<StaffMemberResult>>
    {
        private readonly IStaffService _staffService = staffService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpGet(Route.StaffRoutes.List)]
        public override async Task<ActionResult<List<StaffMemberResult>>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();
            return Ok(await _staffService.ListAsync(teacherUserId));
        }
    }
}
