using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Admin.Audit
{
    public class AdminAuditRequest
    {
        public int? TeacherUserId { get; set; }
    }

    /// <summary>The whole change log, or one teacher's slice of it.</summary>
    [Authorize(Roles = "SuperAdmin")]
    public class AdminAudit(IAdminService adminService)
        : EndpointsAsync.WithRequest<AdminAuditRequest>.WithActionResult<List<StaffAuditResult>>
    {
        private readonly IAdminService _adminService = adminService;

        [HttpGet(Route.AdminRoutes.Audit)]
        public override async Task<ActionResult<List<StaffAuditResult>>> HandleAsync([FromQuery] AdminAuditRequest request, CancellationToken cancellationToken = default)
            => Ok(await _adminService.ReadAuditAsync(request.TeacherUserId));
    }
}
