using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.PaymentImplemention;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Payment.Checkout
{
    [Authorize(Roles = "Student")]
    public class PaymentCheckout(IPaymentService paymentService) : EndpointsAsync.WithRequest<PaymentCheckoutOperationContract>.WithActionResult<PaymentCheckoutResult>
    {
        private readonly IPaymentService _paymentService = paymentService;

        /// <summary>Creates a pending payment for a course and returns the gateway checkout link.</summary>
        [HttpPost(Route.PaymentRoutes.Checkout)]
        public override async Task<ActionResult<PaymentCheckoutResult>> HandleAsync(PaymentCheckoutOperationContract request, CancellationToken cancellationToken = default)
        {
            // The student is the caller, taken from the token: he can only pay for himself.
            var result = await _paymentService.CheckoutAsync(HttpContext.Guard().CallerId, request.CourseId);

            return Ok(result);
        }
    }
}
