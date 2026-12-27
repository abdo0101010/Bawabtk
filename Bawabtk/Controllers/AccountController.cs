using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// Password reset and refresh tokens. The first two endpoints are anonymous (the user has no
    /// token yet); the refresh endpoint is anonymous because an expired access token cannot
    /// authenticate it, so the refresh token itself is the proof.
    /// </summary>
    [ApiController]
    [Route("User")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountSecurityService _accountSecurity;

        public AccountController(IAccountSecurityService accountSecurity)
        {
            _accountSecurity = accountSecurity;
        }

        /// <summary>
        /// Step one of a forgotten password: sends a 6-digit code to the account's email or WhatsApp.
        /// The answer is the same whether or not the account exists.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("PasswordReset/Request")]
        public async Task<IActionResult> RequestPasswordReset([FromBody] PasswordResetRequest body, CancellationToken cancellationToken = default)
        {
            if (body == null || string.IsNullOrWhiteSpace(body.EmailOrPhone))
                return BadRequest(new { message = "اكتب البريد الإلكتروني أو رقم الموبايل" });

            var result = await _accountSecurity.RequestPasswordResetAsync(body.EmailOrPhone);

            // Sent stays on the server: the client only ever sees the generic sentence.
            return Ok(new { message = result.Message });
        }

        /// <summary>Step two: sets the new password with the code that arrived.</summary>
        [AllowAnonymous]
        [HttpPost("PasswordReset/Confirm")]
        public async Task<IActionResult> ConfirmPasswordReset([FromBody] PasswordResetConfirmRequest body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "مش قادرين نقرا الطلب، جرب تاني" });

            await _accountSecurity.ConfirmPasswordResetAsync(body.EmailOrPhone, body.Code, body.NewPassword);

            return Ok(new { message = "تم تغيير كلمة السر، تقدر تدخل بيها دلوقتي" });
        }

        /// <summary>Issues a refresh token for the signed-in caller, right after login.</summary>
        [Authorize]
        [HttpPost("Token/Issue")]
        public async Task<IActionResult> IssueRefreshToken(CancellationToken cancellationToken = default)
        {
            var result = await _accountSecurity.IssueRefreshTokenAsync(HttpContext.Guard().CallerId, ClientIp());

            return Ok(result);
        }

        /// <summary>Exchanges a refresh token for a new access token and a new refresh token.</summary>
        [AllowAnonymous]
        [HttpPost("Token/Refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest body, CancellationToken cancellationToken = default)
        {
            if (body == null || string.IsNullOrWhiteSpace(body.RefreshToken))
                return BadRequest(new { message = "send the refresh token" });

            var result = await _accountSecurity.RefreshAsync(body.RefreshToken, ClientIp());

            return Ok(result);
        }

        /// <summary>Ends a session: the refresh token can never be used again.</summary>
        [Authorize]
        [HttpPost("Token/Revoke")]
        public async Task<IActionResult> Revoke([FromBody] RefreshTokenRequest body, CancellationToken cancellationToken = default)
        {
            if (body == null || string.IsNullOrWhiteSpace(body.RefreshToken))
                return BadRequest(new { message = "send the refresh token" });

            await _accountSecurity.RevokeRefreshTokenAsync(HttpContext.Guard().CallerId, body.RefreshToken);

            return Ok(new { message = "the session has been closed" });
        }

        private string? ClientIp()
        {
            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }
    }

    public class PasswordResetRequest
    {
        /// <summary>Email or phone number of the account.</summary>
        public string EmailOrPhone { get; set; } = string.Empty;
    }

    public class PasswordResetConfirmRequest
    {
        /// <summary>Email or phone number of the account the code was sent to.</summary>
        public string EmailOrPhone { get; set; } = string.Empty;

        /// <summary>The 6-digit code from the email or the WhatsApp message.</summary>
        public string Code { get; set; } = string.Empty;

        public string NewPassword { get; set; } = string.Empty;
    }

    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }
}
