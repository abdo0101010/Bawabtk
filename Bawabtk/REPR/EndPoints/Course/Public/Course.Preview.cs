using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Courses.Results;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.Course.Public
{
    /// <summary>
    /// The free preview of a course: the one lesson the teacher marked, as a signed address that
    /// expires in minutes and only plays for the visitor it was issued to. Only media uploaded to
    /// the platform is offered - an external video link is refused with a reason the screen explains.
    /// </summary>
    [AllowAnonymous]
    public class PublicCoursePreview(IPreviewMediaService preview) : EndpointsAsync.WithRequest<PreviewRequest>.WithActionResult<PreviewLink>
    {
        /// <summary>The cookie that must come back with the stream request.</summary>
        public const string CookieName = "bw_preview";

        /// <summary>The session the visitor had before this call, kept alive while the player swaps over.</summary>
        public const string PreviousCookieName = "bw_preview_prev";

        private readonly IPreviewMediaService _preview = preview;

        [HttpGet(Route.PublicRoutes.Preview)]
        public override async Task<ActionResult<PreviewLink>> HandleAsync(PreviewRequest request, CancellationToken cancellationToken = default)
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            var link = await _preview.CreatePreviewLinkAsync(request.CourseId, baseUrl, ClientAddress.Of(HttpContext), cancellationToken);

            // An unknown course is a 404; everything else is an answer the screen can render.
            if (link.Reason == "course_not_found")
                throw new ResultException(link.Message, (int)HttpStatusCode.NotFound);

            if (link.Available && !string.IsNullOrWhiteSpace(link.SessionId))
            {
                var current = Request.Cookies[CookieName];

                // The address alone is not enough to play: the browser has to carry this cookie too.
                var options = new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Path = "/Public",
                    MaxAge = TimeSpan.FromSeconds(link.ExpiresInSeconds)
                };

                // A renewal must not cut the video that is playing right now, so the session in use
                // becomes the previous one and stays acceptable for as long as it was valid.
                if (!string.IsNullOrWhiteSpace(current))
                    Response.Cookies.Append(PreviousCookieName, current, options);

                Response.Cookies.Append(CookieName, link.SessionId, options);
            }

            return Ok(link);
        }
    }

    public class PreviewRequest
    {
        [FromRoute]
        public Guid CourseId { get; set; }
    }
}
