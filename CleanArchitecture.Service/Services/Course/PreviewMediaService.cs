using System.Security.Cryptography;
using System.Text;
using CleanArchitecture.Core.Entites.Courses.Results;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Security;
using huzcodes.Persistence.Interfaces.Repositories;
using static CleanArchitecture.Core.Entites.Enums;
using AttachmentEntity = CleanArchitecture.Core.Entites.CourseLessons.LessonAttachment;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using LessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using ModuleEntity = CleanArchitecture.Core.Entites.CourseModules.CourseModule;

namespace CleanArchitecture.Service.Services.Course
{
    /// <summary>
    /// Signs a short-lived address for the one lesson a teacher marked as the free preview.
    /// The address carries the attachment id, an expiry, a session id and a tag of the caller's
    /// address, all signed with the same key the API signs tokens with: nothing is stored, an
    /// expired address is simply dead, and a copied address does not play for someone else.
    /// This makes sharing the preview expensive, not impossible - a screen recording cannot be
    /// stopped by any of it.
    /// </summary>
    public class PreviewMediaService(
        IRepository<CourseEntity> courseRepo,
        IRepository<ModuleEntity> moduleRepo,
        IRepository<LessonEntity> lessonRepo,
        IRepository<AttachmentEntity> attachmentRepo) : IPreviewMediaService
    {
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<ModuleEntity> _moduleRepo = moduleRepo;
        private readonly IRepository<LessonEntity> _lessonRepo = lessonRepo;
        private readonly IRepository<AttachmentEntity> _attachmentRepo = attachmentRepo;

        /// <summary>How long a preview address stays usable.</summary>
        private const int PreviewTokenMinutes = 5;

        private const string UploadsPrefix = "/uploads/";

        public async Task<PreviewLink> CreatePreviewLinkAsync(Guid courseId, string publicBaseUrl, string clientKey, CancellationToken cancellationToken = default)
        {
            if (courseId == Guid.Empty)
                return Refused("course_not_found", "الكورس مش موجود");

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.PublishedCourseByIdSpecification(courseId));

            if (course == null)
                return Refused("course_not_found", "الكورس مش موجود");

            var modules = await _moduleRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByCourseIdsSpecification(new[] { course.Id }));

            if (modules.Count == 0)
                return Refused("no_preview_lesson", "الكورس ده لسه مفيش فيه درس معاينة");

            var moduleIds = modules.Select(m => m.Id).ToArray();

            var lessons = await _lessonRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByModuleIdsSpecification(moduleIds));

            // The teacher marks a lesson with IsFreePreview. If more than one is marked, the first
            // one in the course order is the preview, so the answer is always the same lesson.
            var previewLesson = modules
                .OrderBy(m => m.SortOrder)
                .SelectMany(module => lessons
                    .Where(l => l.ModuleId == module.Id && l.IsFreePreview)
                    .OrderBy(l => l.SortOrder)
                    .Select(lesson => new { Lesson = lesson, Module = module }))
                .FirstOrDefault();

            if (previewLesson == null)
                return Refused("no_preview_lesson", "الكورس ده مفيش فيه درس معاينة");

            var attachments = await _attachmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByLessonIdSpecification(previewLesson.Lesson.Id));

            var video = attachments
                .Where(a => a.Kind == AttachmentKind.Video && IsUploadedMedia(a.StoragePath))
                .OrderBy(a => a.CreatedOn)
                .FirstOrDefault();

            if (video == null)
            {
                // The lesson has a video, but it is a link to somewhere else (YouTube and the like).
                // Handing that link out would make the preview pointless, so it is refused.
                var hasExternalVideo = !string.IsNullOrWhiteSpace(previewLesson.Lesson.VideoUrl);

                return hasExternalVideo
                    ? Refused("external_link", "المعاينة متاحة للفيديوهات المرفوعة على المنصة بس، الدرس ده فيديوهاته لينك خارجي")
                    : Refused("no_uploaded_video", "درس المعاينة لسه مفيش فيه فيديو مرفوع على المنصة");
            }

            var sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
            var expiresAt = DateTimeOffset.Now.AddMinutes(PreviewTokenMinutes);
            var token = Sign(video._LessonAttachmentId, expiresAt, sessionId, clientKey);

            return new PreviewLink
            {
                Available = true,
                Message = "المعاينة جاهزة",
                LessonTitle = previewLesson.Lesson.Title,
                ModuleTitle = previewLesson.Module.Title,
                DurationMinutes = previewLesson.Lesson.DurationInMinutes,
                StreamUrl = publicBaseUrl.TrimEnd('/') + "/Public/Preview/" + token,
                ExpiresAt = expiresAt,
                ExpiresInSeconds = PreviewTokenMinutes * 60,
                SessionId = sessionId
            };
        }

        public async Task<PreviewStreamOutcome> ResolveAsync(string token, string webRootPath, string clientKey, string? sessionCookie, string? previousSessionCookie, CancellationToken cancellationToken = default)
        {
            if (!TryReadPayload(token, out var attachmentGuid, out var expiresAt, out var sessionId, out var addressTag))
                return Failed("invalid");

            // Expired and "this is not the same viewer" answer the same way: ask for a new address.
            // A phone that moved between carriers gets a fresh one on the next request.
            if (expiresAt <= DateTimeOffset.Now)
                return Failed("expired");

            // The screen asks for the next address before the current one runs out, so for a moment
            // two addresses are alive. Accepting the previous session keeps playback running while
            // the player swaps over instead of failing mid-video.
            var cookieMatches = FixedTimeEquals(sessionCookie, sessionId)
                                || FixedTimeEquals(previousSessionCookie, sessionId);

            if (!cookieMatches)
                return Failed("expired");

            if (!FixedTimeEquals(AddressTag(clientKey), addressTag))
                return Failed("expired");

            var attachment = await _attachmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByAttachmentIdSpecification(attachmentGuid));

            if (attachment == null || attachment.Kind != AttachmentKind.Video || !IsUploadedMedia(attachment.StoragePath))
                return Failed("invalid");

            var relative = attachment.StoragePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(webRootPath, relative);

            if (!File.Exists(fullPath))
                return Failed("invalid");

            return new PreviewStreamOutcome
            {
                File = new PreviewMediaFile
                {
                    FullPath = fullPath,
                    ContentType = string.IsNullOrWhiteSpace(attachment.MimeType) ? "video/mp4" : attachment.MimeType,
                    SizeBytes = attachment.SizeBytes
                }
            };
        }

        /// <summary>Only files this platform stores can be streamed; a link to another host cannot.</summary>
        private static bool IsUploadedMedia(string? storagePath)
            => !string.IsNullOrWhiteSpace(storagePath)
               && storagePath.StartsWith(UploadsPrefix, StringComparison.OrdinalIgnoreCase)
               && !storagePath.StartsWith("//", StringComparison.Ordinal);

        private static PreviewLink Refused(string reason, string message) => new()
        {
            Available = false,
            Reason = reason,
            Message = message
        };

        private static PreviewStreamOutcome Failed(string failure) => new() { Failure = failure };

        /// <summary>A short tag of the caller's address: enough to compare, useless to read back.</summary>
        private static string AddressTag(string? clientKey)
        {
            var value = string.IsNullOrWhiteSpace(clientKey) ? "unknown" : clientKey.Trim();
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
            return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
        }

        private static string Sign(Guid attachmentId, DateTimeOffset expiresAt, string sessionId, string clientKey)
        {
            var payload = $"{attachmentId:N}|{expiresAt.ToUnixTimeSeconds()}|{sessionId}|{AddressTag(clientKey)}";
            var payloadBytes = Encoding.UTF8.GetBytes(payload);
            var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(JwtKeyProvider.Value), payloadBytes);

            return Base64Url(payloadBytes) + "." + Base64Url(signature);
        }

        private static bool TryReadPayload(string? token, out Guid attachmentId, out DateTimeOffset expiresAt, out string sessionId, out string addressTag)
        {
            attachmentId = Guid.Empty;
            expiresAt = DateTimeOffset.MinValue;
            sessionId = string.Empty;
            addressTag = string.Empty;

            if (string.IsNullOrWhiteSpace(token))
                return false;

            var parts = token.Split('.');
            if (parts.Length != 2)
                return false;

            byte[] payloadBytes;
            byte[] signatureBytes;

            try
            {
                payloadBytes = FromBase64Url(parts[0]);
                signatureBytes = FromBase64Url(parts[1]);
            }
            catch (FormatException)
            {
                return false;
            }

            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(JwtKeyProvider.Value), payloadBytes);

            if (!CryptographicOperations.FixedTimeEquals(expected, signatureBytes))
                return false;

            var payload = Encoding.UTF8.GetString(payloadBytes).Split('|');
            if (payload.Length != 4)
                return false;

            if (!Guid.TryParseExact(payload[0], "N", out attachmentId))
                return false;

            if (!long.TryParse(payload[1], out var expiryUnix))
                return false;

            // Expiry and the address tag are inside the signed payload, so neither can be changed.
            expiresAt = DateTimeOffset.FromUnixTimeSeconds(expiryUnix);
            sessionId = payload[2];
            addressTag = payload[3];

            return true;
        }

        private static bool FixedTimeEquals(string? left, string? right)
        {
            if (left == null || right == null)
                return false;

            var leftBytes = Encoding.UTF8.GetBytes(left);
            var rightBytes = Encoding.UTF8.GetBytes(right);

            return leftBytes.Length == rightBytes.Length
                   && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }

        private static string Base64Url(byte[] bytes)
            => Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

        private static byte[] FromBase64Url(string value)
        {
            var padded = value.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
            return Convert.FromBase64String(padded);
        }
    }
}
