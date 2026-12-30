using System.Text;
using System.Text.Json;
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
            => await HandleAsync(paid: true, cancellationToken);

        /// <summary>Failed notification. Configure this URL as the failed webhook URL.</summary>
        [AllowAnonymous]
        [HttpPost(Route.PaymentRoutes.FailedCallback)]
        public async Task<IActionResult> Failed(CancellationToken cancellationToken = default)
            => await HandleAsync(paid: false, cancellationToken);

        private async Task<IActionResult> HandleAsync(bool paid, CancellationToken cancellationToken)
        {
            // Some senders post the payload as a JSON body, some as form fields and some put it
            // on the query string, so accept all three shapes before giving up.
            var body = await ReadBodyAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body))
                body = await ReadFormAsJsonAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body))
                body = ReadQueryAsJson();

            if (string.IsNullOrWhiteSpace(body))
                return BadRequest(new
                {
                    message = "empty body",
                    contentType = Request.ContentType,
                    contentLength = Request.ContentLength,
                    method = Request.Method,
                    queryKeys = Request.Query.Keys.ToArray(),
                    transferEncoding = Request.Headers.TransferEncoding.ToString()
                });

            var accepted = paid
                ? await _paymentService.HandlePaidWebhookAsync(body)
                : await _paymentService.HandleFailedWebhookAsync(body);

            return accepted
                ? Ok(new { received = true })
                : BadRequest(new { message = "the notification could not be verified" });
        }

        private async Task<string> ReadBodyAsync(CancellationToken cancellationToken)
        {
            try
            {
                Request.EnableBuffering();
                Request.Body.Position = 0;

                using var reader = new StreamReader(Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                var text = await reader.ReadToEndAsync(cancellationToken);

                Request.Body.Position = 0;
                return text;
            }
            catch
            {
                return string.Empty;
            }
        }

        private async Task<string> ReadFormAsJsonAsync(CancellationToken cancellationToken)
        {
            if (!Request.HasFormContentType)
                return string.Empty;

            try
            {
                Request.Body.Position = 0;
                var form = await Request.ReadFormAsync(cancellationToken);

                if (form.Count == 0)
                    return string.Empty;

                using var stream = new MemoryStream();
                using (var writer = new Utf8JsonWriter(stream))
                {
                    writer.WriteStartObject();
                    foreach (var field in form)
                        writer.WriteString(field.Key, field.Value.ToString());
                    writer.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
            catch
            {
                return string.Empty;
            }
        }

        private string ReadQueryAsJson()
        {
            if (Request.Query.Count == 0)
                return string.Empty;

            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                foreach (var field in Request.Query)
                    writer.WriteString(field.Key, field.Value.ToString());
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }
}
