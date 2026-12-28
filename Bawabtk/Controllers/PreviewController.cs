using Bawabtk.REPR.EndPoints.Course.Public;
using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// Streams the bytes behind a signed preview address. The signature, the expiry, the cookie
    /// issued with the address and the caller's own address are all checked here, so the address
    /// stops working on its own and the storage path never leaves the server.
    /// </summary>
    [ApiController]
    [Route("Public/Preview")]
    public class PreviewController : ControllerBase
    {
        private readonly IPreviewMediaService _preview;
        private readonly IWebHostEnvironment _environment;

        public PreviewController(IPreviewMediaService preview, IWebHostEnvironment environment)
        {
            _preview = preview;
            _environment = environment;
        }

        [AllowAnonymous]
        [HttpGet("{token}")]
        public async Task<IActionResult> Stream(string token, CancellationToken cancellationToken = default)
        {
            var cookie = Request.Cookies[PublicCoursePreview.CookieName];
            var previousCookie = Request.Cookies[PublicCoursePreview.PreviousCookieName];

            var outcome = await _preview.ResolveAsync(token, WebRootPath(), ClientAddress.Of(HttpContext), cookie, previousCookie, cancellationToken);

            if (outcome.File == null)
            {
                // "expired" is the one the screen retries by asking for a new address; "invalid"
                // means the address itself is wrong and retrying would not help.
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    reason = outcome.Failure ?? "invalid",
                    message = outcome.Failure == "expired"
                        ? "المعاينة انتهت، بنجيبلك لينك جديد"
                        : "لينك المعاينة مش صحيح، افتح الكورس تاني"
                });
            }

            // A preview is watched, not kept: no caching, and no download prompt because no file
            // name is attached to the response.
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            Response.Headers["X-Content-Type-Options"] = "nosniff";

            return PhysicalFile(outcome.File.FullPath, outcome.File.ContentType, enableRangeProcessing: true);
        }

        private string WebRootPath()
        {
            var root = _environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(root))
                root = Path.Combine(_environment.ContentRootPath, "wwwroot");

            Directory.CreateDirectory(root);
            return root;
        }
    }
}
