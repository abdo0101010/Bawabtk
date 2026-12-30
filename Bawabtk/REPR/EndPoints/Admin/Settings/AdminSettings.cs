using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Admin.Settings
{
    /// <summary>The four platform settings the admin may read.</summary>
    [Authorize(Roles = "SuperAdmin")]
    public class AdminSettings(IAdminService adminService)
        : EndpointsAsync.WithoutRequest.WithActionResult<PlatformSettingsResult>
    {
        private readonly IAdminService _adminService = adminService;

        [HttpGet(Route.AdminRoutes.Settings)]
        public override async Task<ActionResult<PlatformSettingsResult>> HandleAsync(CancellationToken cancellationToken = default)
            => Ok(await _adminService.ReadSettingsAsync());
    }

    /// <summary>Saving them; every save is written to the change log with the actor.</summary>
    [Authorize(Roles = "SuperAdmin")]
    public class AdminSettingsSave(IAdminService adminService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<PlatformSettingsResult>.WithActionResult<PlatformSettingsResult>
    {
        private readonly IAdminService _adminService = adminService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPut(Route.AdminRoutes.Settings)]
        public override async Task<ActionResult<PlatformSettingsResult>> HandleAsync(PlatformSettingsResult request, CancellationToken cancellationToken = default)
            => Ok(await _adminService.SaveSettingsAsync(_accessGuard.CallerId, request));
    }
}
