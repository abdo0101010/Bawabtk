using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Payment.Reconcile
{
    public class PaymentReconcileRequest
    {
        [FromRoute(Name = "PaymentId")]
        public Guid PaymentId { get; set; }
    }

    /// <summary>
    /// "What really happened to my payment?" The student asks about his own payment; the API asks
    /// the gateway and settles the row, so a missed webhook no longer leaves him on "still confirming".
    /// </summary>
    [Authorize(Roles = "Student")]
    public class PaymentReconcile(IPaymentService paymentService)
        : EndpointsAsync.WithRequest<PaymentReconcileRequest>.WithActionResult<PaymentReconcileResult>
    {
        private readonly IPaymentService _paymentService = paymentService;

        [HttpPost(Route.PaymentRoutes.Reconcile)]
        public override async Task<ActionResult<PaymentReconcileResult>> HandleAsync(PaymentReconcileRequest request, CancellationToken cancellationToken = default)
            => Ok(await _paymentService.ReconcileAsync(HttpContext.Guard().CallerId, request.PaymentId));
    }
}
