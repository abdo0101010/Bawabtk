using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Staff.Audit
{
    /// <summary>The team history: who changed whose access, and when.</summary>
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class StaffAuditLog(IStaffService staffService, IAccessGuard accessGuard)
        : EndpointsAsync.WithoutRequest.WithActionResult<List<StaffAuditResult>>
    {
        private readonly IStaffService _staffService = staffService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpGet(Route.StaffRoutes.Audit)]
        public override async Task<ActionResult<List<StaffAuditResult>>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();
            return Ok(await _staffService.ReadAuditAsync(teacherUserId));
        }
    }
}
