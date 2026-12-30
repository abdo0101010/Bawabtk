using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Payment.Invoices
{
    [Authorize(Roles = "Student")]
    public class PaymentMyInvoices(IPaymentService paymentService) : EndpointsAsync.WithoutRequest.WithActionResult<List<StudentInvoiceRow>>
    {
        private readonly IPaymentService _paymentService = paymentService;

        /// <summary>The student's own invoices, including a pending one the student can resume paying.</summary>
        [HttpGet(Route.PaymentRoutes.MyInvoices)]
        public override async Task<ActionResult<List<StudentInvoiceRow>>> HandleAsync(CancellationToken cancellationToken = default)
        {
            var result = await _paymentService.ReadMyInvoicesAsync(HttpContext.Guard().CallerId);

            return Ok(result);
        }
    }
}
