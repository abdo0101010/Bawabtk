using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Payment.Policy
{
    /// <summary>Duration, refund terms and live/test mode - readable before signing in.</summary>
    [AllowAnonymous]
    public class PaymentPolicy(IPaymentService paymentService) : EndpointsAsync.WithoutRequest.WithActionResult<PaymentPolicyResult>
    {
        private readonly IPaymentService _paymentService = paymentService;

        [HttpGet(Route.PaymentRoutes.Policy)]
        public override Task<ActionResult<PaymentPolicyResult>> HandleAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ActionResult<PaymentPolicyResult>>(Ok(_paymentService.ReadPolicy()));
        }
    }
}
