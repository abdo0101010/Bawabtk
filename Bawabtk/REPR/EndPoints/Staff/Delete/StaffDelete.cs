using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Staff.Delete
{
    /// <summary>Which staff member to remove.</summary>
    public class StaffDeleteRequest
    {
        [FromRoute(Name = "UserId")]
        public Guid UserId { get; set; }
    }

    /// <summary>
    /// Removes an assistant from the team. If the account has records behind it the removal is
    /// refused and the account is deactivated instead, so no history is orphaned.
    /// </summary>
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class StaffDelete(IStaffService staffService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<StaffDeleteRequest>.WithActionResult<StaffRemoveResult>
    {
        private readonly IStaffService _staffService = staffService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpDelete(Route.StaffRoutes.Delete)]
        public override async Task<ActionResult<StaffRemoveResult>> HandleAsync(StaffDeleteRequest request, CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();

            return Ok(await _staffService.RemoveAsync(teacherUserId, _accessGuard.CallerId, request.UserId));
        }
    }
}
