using Bawabtk.Security;
using CleanArchitecture.Core.Entites.ParentsProfile.Results;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Parents.Portal
{
    /// <summary>The parent's own dashboard: his children, their attendance and their grades.</summary>
    public class MyChildren(IParentPortalService portal) : EndpointsAsync.WithoutRequest.WithActionResult<ParentPortalOverview>
    {
        private readonly IParentPortalService _portal = portal;

        [HttpGet(Route.ParentRoutes.MyChildren)]
        public override async Task<ActionResult<ParentPortalOverview>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!guard.IsParent)
                return Forbid();

            var overview = await _portal.ReadMyChildrenAsync(guard.CallerId, cancellationToken);

            return Ok(overview);
        }
    }

    /// <summary>
    /// The parent changes his own password. This is the way out of the old default, where the
    /// password was the WhatsApp number.
    /// </summary>
    public class MyPassword(IParentPortalService portal) : EndpointsAsync.WithRequest<ParentPasswordRequest>.WithActionResult<ParentPasswordResponse>
    {
        private readonly IParentPortalService _portal = portal;

        [HttpPost(Route.ParentRoutes.MyPassword)]
        public override async Task<ActionResult<ParentPasswordResponse>> HandleAsync(ParentPasswordRequest request, CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!guard.IsParent)
                return Forbid();

            await _portal.ChangeMyPasswordAsync(guard.CallerId, request.CurrentPassword, request.NewPassword, cancellationToken);

            return Ok(new ParentPasswordResponse { Message = "تم تغيير كلمة السر" });
        }
    }

    public class ParentPasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ParentPasswordResponse
    {
        public string Message { get; set; } = string.Empty;
    }
}
