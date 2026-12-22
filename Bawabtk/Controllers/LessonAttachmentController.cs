using CleanArchitecture.Service.Factories;
using CleanArchitecture.Service.Storage;
using Bawabtk.Security;
using CleanArchitecture.Shared.Contract.LessonAttachmentImplemention;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static CleanArchitecture.Core.Entites.Enums;

namespace Bawabtk.Controllers
{
    [ApiController]
    [Route("CourseLesson")]
    public class LessonAttachmentController : ControllerBase
    {
        private const long MaxFileSizeBytes = 500L * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".webm", ".mov", ".m4v",
            ".pdf",
            ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
            ".zip", ".rar",
            ".png", ".jpg", ".jpeg"
        };

        private readonly LessonAttachmentFactory<LessonAttachmentOperationContract, LessonAttachmentContract> _factory;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<LessonAttachmentController> _logger;

        public LessonAttachmentController(
            LessonAttachmentFactory<LessonAttachmentOperationContract, LessonAttachmentContract> factory,
            IWebHostEnvironment environment,
            ILogger<LessonAttachmentController> logger)
        {
            _factory = factory;
            _environment = environment;
            _logger = logger;
        }

        /// <summary>Uploads one file for a lesson and writes the LessonAttachments row.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpPost("{lessonId:guid}/Attachment")]
        [RequestSizeLimit(MaxFileSizeBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxFileSizeBytes)]
        public async Task<IActionResult> Upload(
            Guid lessonId,
            IFormFile? file,
            [FromForm] int? kind,
            CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "choose a file first" });

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
                return BadRequest(new { message = $"file type {extension} is not allowed" });

            // Only the teacher who owns the lesson's course may add files to it.
            if (!await HttpContext.Guard().TeacherOwnsLessonAsync(lessonId))
                return Forbid();

            var webRootPath = WebRootPath();

            var (relativePath, sizeBytes) = await LessonFileStorage.SaveAsync(
                file.OpenReadStream(),
                file.FileName,
                webRootPath,
                lessonId,
                cancellationToken);

            try
            {
                var service = _factory.Build();

                var saved = await service.AddAsync(new LessonAttachmentOperationContract
                {
                    LessonId = lessonId,
                    FileName = Path.GetFileName(file.FileName),
                    MimeType = file.ContentType,
                    SizeBytes = sizeBytes,
                    StoragePath = relativePath,
                    Kind = ReadKind(kind, extension)
                });

                return Ok(saved);
            }
            catch
            {
                // The row was not written, so the file must not stay on disk.
                LessonFileStorage.Delete(relativePath, webRootPath);
                _logger.LogWarning("lesson attachment upload for lesson {LessonId} was rolled back", lessonId);
                throw;
            }
        }

        /// <summary>Lists the files of one lesson with the URL each one is served from.</summary>
        [HttpGet("{lessonId:guid}/Attachment")]
        public async Task<IActionResult> List(Guid lessonId)
        {
            var service = _factory.Build();
            var rows = await service.ReadByLessonAsync(lessonId);
            return Ok(rows);
        }

        private string WebRootPath()
        {
            var root = _environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(root))
                root = Path.Combine(_environment.ContentRootPath, "wwwroot");

            Directory.CreateDirectory(root);
            return root;
        }

        private static AttachmentKind ReadKind(int? requested, string extension)
        {
            if (requested.HasValue && Enum.IsDefined(typeof(AttachmentKind), requested.Value))
                return (AttachmentKind)requested.Value;

            return extension.ToLowerInvariant() switch
            {
                ".mp4" or ".webm" or ".mov" or ".m4v" => AttachmentKind.Video,
                ".pdf" => AttachmentKind.Pdf,
                _ => AttachmentKind.Other
            };
        }
    }
}
