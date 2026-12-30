using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Staff;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Admin.Staff
{
    /// <summary>One teacher's team, as the admin sees it.</summary>
    [Authorize(Roles = "SuperAdmin")]
    public class AdminStaffList(IAdminService adminService)
        : EndpointsAsync.WithRequest<AdminStaffListRequest>.WithActionResult<List<StaffMemberResult>>
    {
        private readonly IAdminService _adminService = adminService;

        [HttpGet(Route.AdminRoutes.Staff)]
        public override async Task<ActionResult<List<StaffMemberResult>>> HandleAsync([FromQuery] AdminStaffListRequest request, CancellationToken cancellationToken = default)
            => Ok(await _adminService.ListStaffAsync(request.TeacherUserId));
    }

    public class AdminStaffListRequest
    {
        public int TeacherUserId { get; set; }
    }

    /// <summary>Switching one assistant off or on, for any teacher.</summary>
    public class AdminStaffActiveRequest
    {
        [FromRoute(Name = "UserId")]
        public Guid UserId { get; set; }

        public int TeacherUserId { get; set; }
        public bool Active { get; set; }
    }

    [Authorize(Roles = "SuperAdmin")]
    public class AdminStaffActive(IAdminService adminService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<AdminStaffActiveRequest>.WithActionResult<StaffMemberResult>
    {
        private readonly IAdminService _adminService = adminService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.AdminRoutes.StaffActive)]
        public override async Task<ActionResult<StaffMemberResult>> HandleAsync(AdminStaffActiveRequest request, CancellationToken cancellationToken = default)
            => Ok(await _adminService.SetStaffActiveAsync(_accessGuard.CallerId, request.TeacherUserId, request.UserId, request.Active));
    }

    /// <summary>Granting or lowering one assistant's permissions, for any teacher.</summary>
    public class AdminStaffPermissionsRequest
    {
        [FromRoute(Name = "UserId")]
        public Guid UserId { get; set; }

        public int TeacherUserId { get; set; }
        public List<AdminStaffPermissionItem> Permissions { get; set; } = new();
    }

    public class AdminStaffPermissionItem
    {
        [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
        public StaffScope Scope { get; set; }

        [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
        public StaffLevel Level { get; set; }
    }

    [Authorize(Roles = "SuperAdmin")]
    public class AdminStaffPermissions(IAdminService adminService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<AdminStaffPermissionsRequest>.WithActionResult<StaffMemberResult>
    {
        private readonly IAdminService _adminService = adminService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.AdminRoutes.StaffPermissions)]
        public override async Task<ActionResult<StaffMemberResult>> HandleAsync(AdminStaffPermissionsRequest request, CancellationToken cancellationToken = default)
        {
            var commands = request.Permissions
                .Select(p => new StaffPermissionCommand { Scope = p.Scope, Level = p.Level })
                .ToList();

            return Ok(await _adminService.SetStaffPermissionsAsync(_accessGuard.CallerId, request.TeacherUserId, request.UserId, commands));
        }
    }
}
