using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Admin.Teachers
{
    /// <summary>Every teacher on the platform, with their counts and revenue.</summary>
    [Authorize(Roles = "SuperAdmin")]
    public class AdminTeachers(IAdminService adminService)
        : EndpointsAsync.WithoutRequest.WithActionResult<List<AdminTeacherResult>>
    {
        private readonly IAdminService _adminService = adminService;

        [HttpGet(Route.AdminRoutes.Teachers)]
        public override async Task<ActionResult<List<AdminTeacherResult>>> HandleAsync(CancellationToken cancellationToken = default)
            => Ok(await _adminService.ListTeachersAsync());
    }

    /// <summary>Switching a teacher account off or back on.</summary>
    public class AdminTeacherActiveRequest
    {
        [FromRoute(Name = "UserId")]
        public Guid UserId { get; set; }

        public bool Active { get; set; }
    }

    [Authorize(Roles = "SuperAdmin")]
    public class AdminTeacherActive(IAdminService adminService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<AdminTeacherActiveRequest>.WithActionResult<AdminTeacherResult>
    {
        private readonly IAdminService _adminService = adminService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.AdminRoutes.TeacherActive)]
        public override async Task<ActionResult<AdminTeacherResult>> HandleAsync(AdminTeacherActiveRequest request, CancellationToken cancellationToken = default)
            => Ok(await _adminService.SetTeacherActiveAsync(_accessGuard.CallerId, request.UserId, request.Active));
    }
}
