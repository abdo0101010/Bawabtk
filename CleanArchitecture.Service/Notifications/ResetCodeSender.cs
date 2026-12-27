using System.Net;
using Microsoft.Extensions.Logging;
using System.Net.Mail;
using System.Text;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Security;

namespace CleanArchitecture.Service.Notifications
{
    /// <summary>
    /// Delivers a reset code. Email through the project mailbox when SMTP is configured, then the
    /// n8n WhatsApp webhook when that is on. Both off means the code is only written to the log,
    /// which is what a deployment without a mail account looks like - the API still answers the
    /// same generic message either way.
    /// </summary>
    public class ResetCodeSender(
        AccountSecuritySettings security,
        IN8nWebhookService webhook,
        ILogger<ResetCodeSender> logger) : IResetCodeSender
    {
        private readonly AccountSecuritySettings _security = security;
        private readonly IN8nWebhookService _webhook = webhook;
        private readonly ILogger<ResetCodeSender> _logger = logger;

        public async Task<ResetCodeDelivery> SendAsync(string? email, string? phoneNumber, string fullName, string code, CancellationToken cancellationToken = default)
        {
            var result = new ResetCodeDelivery();

            if (!string.IsNullOrWhiteSpace(email) && _security.Smtp.IsConfigured)
            {
                var sent = await SendByEmailAsync(email!, fullName, code);
                if (sent.Sent)
                    return sent;

                result = sent;
            }

            var whatsApp = await SendByWhatsAppAsync(phoneNumber, fullName, code, cancellationToken);
            if (whatsApp.Sent)
                return whatsApp;

            if (string.IsNullOrWhiteSpace(result.Error))
                result = whatsApp;

            _logger.LogWarning("Password reset code could not be delivered: {Error}", result.Error ?? "no channel is configured");
            return result;
        }

        private async Task<ResetCodeDelivery> SendByEmailAsync(string email, string fullName, string code)
        {
            var smtp = _security.Smtp;
            var minutes = Math.Max(5, _security.PasswordResetCodeMinutes);

            try
            {
                using var client = new SmtpClient(smtp.Host, smtp.Port)
                {
                    EnableSsl = smtp.EnableSsl,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false
                };

                if (!string.IsNullOrWhiteSpace(smtp.User))
                    client.Credentials = new NetworkCredential(smtp.User, smtp.Password);

                using var message = new MailMessage
                {
                    From = new MailAddress(smtp.FromAddress, smtp.FromName, Encoding.UTF8),
                    Subject = "كود استعادة كلمة السر - بوابتك",
                    Body = BuildBody(fullName, code, minutes),
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8,
                    IsBodyHtml = false
                };
                message.To.Add(email);

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                await client.SendMailAsync(message, timeout.Token);

                return new ResetCodeDelivery { Sent = true, Channel = "email" };
            }
            catch (Exception ex)
            {
                return new ResetCodeDelivery { Sent = false, Channel = "email", Error = Trim(ex.Message, 250) };
            }
        }

        private async Task<ResetCodeDelivery> SendByWhatsAppAsync(string? phoneNumber, string fullName, string code, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return new ResetCodeDelivery { Sent = false, Channel = "whatsapp", Error = "the account has no phone number" };

            var minutes = Math.Max(5, _security.PasswordResetCodeMinutes);

            // The event name and the two fields are fixed by the n8n workflow; the Code node builds the Arabic message.
            var sent = await _webhook.SendEventAsync(
                "password_reset_code",
                phoneNumber!,
                fullName,
                new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["expiresInMinutes"] = minutes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                },
                cancellationToken);

            return sent
                ? new ResetCodeDelivery { Sent = true, Channel = "whatsapp" }
                : new ResetCodeDelivery { Sent = false, Channel = "whatsapp", Error = "the WhatsApp webhook did not accept the event" };
        }

        private static string BuildBody(string fullName, string code, int minutes)
        {
            var name = string.IsNullOrWhiteSpace(fullName) ? string.Empty : $"أهلاً {fullName},\n\n";

            return $"{name}كود استعادة كلمة السر في بوابتك:\n\n    {code}\n\nالكود صالح {minutes} دقايق وبعدها لازم تطلب كود جديد.\nلو مش انت اللي طلبت استعادة كلمة السر، متعملش حاجة، وحسابك زي ما هو.\n\nبوابتك";
        }

        private static string Trim(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}
