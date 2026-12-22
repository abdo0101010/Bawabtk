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

        /// <summary>Step one of a forgotten password: creates a reset token.</summary>
        [AllowAnonymous]
        [HttpPost("PasswordReset/Request")]
        public async Task<IActionResult> RequestPasswordReset([FromBody] PasswordResetRequest body, CancellationToken cancellationToken = default)
        {
            if (body == null || string.IsNullOrWhiteSpace(body.EmailOrPhone))
                return BadRequest(new { message = "send the email or the phone number" });

            var result = await _accountSecurity.RequestPasswordResetAsync(body.EmailOrPhone);

            return Ok(result);
        }

        /// <summary>Step two: sets the new password with the token.</summary>
        [AllowAnonymous]
        [HttpPost("PasswordReset/Confirm")]
        public async Task<IActionResult> ConfirmPasswordReset([FromBody] PasswordResetConfirmRequest body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            await _accountSecurity.ConfirmPasswordResetAsync(body.ResetToken, body.NewPassword);

            return Ok(new { message = "the password has been changed" });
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
        public string ResetToken { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }
}
