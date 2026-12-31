using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Staff;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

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

        public int? TeacherUserId { get; set; }
        public bool? Active { get; set; }
        public bool? IsActive { get; set; }
    }

    public class AdminStaffActiveBody
    {
        public int? TeacherUserId { get; set; }
        public bool? Active { get; set; }
        public bool? IsActive { get; set; }
    }

    [Authorize(Roles = "SuperAdmin")]
    public class AdminStaffActive(IAdminService adminService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<AdminStaffActiveRequest>.WithActionResult<StaffMemberResult>
    {
        private readonly IAdminService _adminService = adminService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.AdminRoutes.StaffActive)]
        public override async Task<ActionResult<StaffMemberResult>> HandleAsync(AdminStaffActiveRequest request, CancellationToken cancellationToken = default)
        {
            // Same rule as the teacher switch: the route carries the user, the JSON body carries the rest.
            var body = await JsonBody.ReadAsync<AdminStaffActiveBody>(HttpContext);

            var userId = request.UserId != Guid.Empty
                ? request.UserId
                : Guid.TryParse(HttpContext.Request.RouteValues["UserId"]?.ToString(), out var routeId)
                    ? routeId
                    : Guid.Empty;

            if (userId == Guid.Empty)
                throw new ResultException("المساعد مش موجود", (int)HttpStatusCode.NotFound);

            var teacherUserId = request.TeacherUserId ?? body?.TeacherUserId;
            var active = request.IsActive ?? request.Active ?? body?.IsActive ?? body?.Active;

            if (active == null && bool.TryParse(HttpContext.Request.Query["active"], out var fromQuery))
                active = fromQuery;

            if (teacherUserId == null)
                throw new ResultException("لازم تحدد المعلم", (int)HttpStatusCode.BadRequest);

            if (active == null)
                throw new ResultException("لازم تحدد إذا كان الحساب يتفعّل أو يتوقف", (int)HttpStatusCode.BadRequest);

            return Ok(await _adminService.SetStaffActiveAsync(_accessGuard.CallerId, teacherUserId.Value, userId, active.Value));
        }
    }

    /// <summary>Granting or lowering one assistant's permissions, for any teacher.</summary>
    public class AdminStaffPermissionsRequest
    {
        [FromRoute(Name = "UserId")]
        public Guid UserId { get; set; }

        public int? TeacherUserId { get; set; }
        public List<AdminStaffPermissionItem>? Permissions { get; set; }
    }

    public class AdminStaffPermissionsBody
    {
        public int? TeacherUserId { get; set; }
        public List<AdminStaffPermissionItem>? Permissions { get; set; }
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
            var body = await JsonBody.ReadAsync<AdminStaffPermissionsBody>(HttpContext);

            var userId = request.UserId != Guid.Empty
                ? request.UserId
                : Guid.TryParse(HttpContext.Request.RouteValues["UserId"]?.ToString(), out var routeId)
                    ? routeId
                    : Guid.Empty;

            if (userId == Guid.Empty)
                throw new ResultException("المساعد مش موجود", (int)HttpStatusCode.NotFound);

            var teacherUserId = request.TeacherUserId ?? body?.TeacherUserId;
            var permissions = request.Permissions ?? body?.Permissions ?? new List<AdminStaffPermissionItem>();

            if (teacherUserId == null)
                throw new ResultException("لازم تحدد المعلم", (int)HttpStatusCode.BadRequest);

            var commands = permissions
                .Select(p => new StaffPermissionCommand { Scope = p.Scope, Level = p.Level })
                .ToList();

            return Ok(await _adminService.SetStaffPermissionsAsync(_accessGuard.CallerId, teacherUserId.Value, userId, commands));
        }
    }
}
