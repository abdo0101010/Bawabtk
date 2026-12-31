using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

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

        public bool? Active { get; set; }
        public bool? IsActive { get; set; }
    }

    public class AdminTeacherActiveBody
    {
        public bool? Active { get; set; }
        public bool? IsActive { get; set; }
    }

    [Authorize(Roles = "SuperAdmin")]
    public class AdminTeacherActive(IAdminService adminService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<AdminTeacherActiveRequest>.WithActionResult<AdminTeacherResult>
    {
        private readonly IAdminService _adminService = adminService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.AdminRoutes.TeacherActive)]
        public override async Task<ActionResult<AdminTeacherResult>> HandleAsync(AdminTeacherActiveRequest request, CancellationToken cancellationToken = default)
        {
            // The id comes from the URL. The flag is read from the JSON body by hand: a request model
            // that carries a route value is bound from the URL only, so the body never reached it and
            // `active` arrived as false every time - the button could only ever switch an account off.
            var body = await JsonBody.ReadAsync<AdminTeacherActiveBody>(HttpContext);

            var userId = request.UserId != Guid.Empty
                ? request.UserId
                : Guid.TryParse(HttpContext.Request.RouteValues["UserId"]?.ToString(), out var routeId)
                    ? routeId
                    : Guid.Empty;

            if (userId == Guid.Empty)
                throw new ResultException("المعلم مش موجود", (int)HttpStatusCode.NotFound);

            var active = request.IsActive ?? request.Active ?? body?.IsActive ?? body?.Active;

            if (active == null && bool.TryParse(HttpContext.Request.Query["active"], out var fromQuery))
                active = fromQuery;

            if (active == null)
                throw new ResultException("لازم تحدد إذا كان الحساب يتفعّل أو يتوقف", (int)HttpStatusCode.BadRequest);

            return Ok(await _adminService.SetTeacherActiveAsync(_accessGuard.CallerId, userId, active.Value));
        }
    }
}
