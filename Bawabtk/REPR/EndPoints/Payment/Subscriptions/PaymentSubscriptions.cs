using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Payment.Subscriptions
{
    [Authorize(Roles = "Student")]
    public class PaymentSubscriptions(IPaymentService paymentService) : EndpointsAsync.WithoutRequest.WithActionResult<List<StudentSubscriptionResult>>
    {
        private readonly IPaymentService _paymentService = paymentService;

        /// <summary>The student's own active subscriptions.</summary>
        [HttpGet(Route.PaymentRoutes.MySubscriptions)]
        public override async Task<ActionResult<List<StudentSubscriptionResult>>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var result = await _paymentService.ReadMySubscriptionsAsync(HttpContext.Guard().CallerId);

            return Ok(result);
        }
    }
}
