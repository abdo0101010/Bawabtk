using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Payment.Log
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class PaymentLog(IPaymentService paymentService, IAccessGuard accessGuard) : EndpointsAsync.WithoutRequest.WithActionResult<TeacherPaymentLog>
    {
        private readonly IPaymentService _paymentService = paymentService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        /// <summary>Every payment of every course this teacher owns, fed by the gateway webhook.</summary>
        [HttpGet(Route.PaymentRoutes.Log)]
        public override async Task<ActionResult<TeacherPaymentLog>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();

            var result = await _paymentService.ReadTeacherLogAsync(teacherUserId);

            return Ok(result);
        }
    }
}
