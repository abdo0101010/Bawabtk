using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Admin.Payments
{
    public class AdminPaymentsRequest
    {
        public Guid? TeacherUserId { get; set; }
        public string? Status { get; set; }
        public DateTimeOffset? From { get; set; }
        public DateTimeOffset? To { get; set; }
    }

    /// <summary>
    /// Every payment on the platform, read only, filterable by teacher, status and date.
    /// No refund and no money movement is exposed here on purpose.
    /// </summary>
    [Authorize(Roles = "SuperAdmin")]
    public class AdminPayments(IAdminService adminService)
        : EndpointsAsync.WithRequest<AdminPaymentsRequest>.WithActionResult<List<TeacherPaymentRow>>
    {
        private readonly IAdminService _adminService = adminService;

        [HttpGet(Route.AdminRoutes.Payments)]
        public override async Task<ActionResult<List<TeacherPaymentRow>>> HandleAsync([FromQuery] AdminPaymentsRequest request, CancellationToken cancellationToken = default)
            => Ok(await _adminService.ListPaymentsAsync(request.TeacherUserId, request.Status, request.From, request.To));
    }
}
