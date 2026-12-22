using CleanArchitecture.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// The two webhooks the gateway calls after a payment attempt. They are anonymous by
    /// nature (no user token is present), so the signature check inside the service is what
    /// decides whether the call is accepted.
    /// </summary>
    [ApiController]
    public class PaymentWebhookController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentWebhookController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        /// <summary>Paid / pending notification. Configure this URL as the webhook URL.</summary>
        [AllowAnonymous]
        [HttpPost(Route.PaymentRoutes.Callback)]
        public async Task<IActionResult> Paid(CancellationToken cancellationToken = default)
        {
            var body = await ReadBodyAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body))
                return BadRequest(new { message = "empty body" });

            var accepted = await _paymentService.HandlePaidWebhookAsync(body);

            return accepted
                ? Ok(new { received = true })
                : BadRequest(new { message = "the notification could not be verified" });
        }

        /// <summary>Failed notification. Configure this URL as the failed webhook.</summary>
        [AllowAnonymous]
        [HttpPost(Route.PaymentRoutes.FailedCallback)]
        public async Task<IActionResult> Failed(CancellationToken cancellationToken = default)
        {
            var body = await ReadBodyAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body))
                return BadRequest(new { message = "empty body" });

            var accepted = await _paymentService.HandleFailedWebhookAsync(body);

            return accepted
                ? Ok(new { received = true })
                : BadRequest(new { message = "the notification could not be verified" });
        }

        private async Task<string> ReadBodyAsync(CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(Request.Body);
            return await reader.ReadToEndAsync(cancellationToken);
        }
    }
}
