using CleanArchitecture.Service.Factories;
using CleanArchitecture.Service.Storage;
using Bawabtk.Security;
using CleanArchitecture.Shared.Contract.UserProfileImplemention;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    [ApiController]
    public class ProfilePhotoController : ControllerBase
    {
        private const long MaxPhotoSizeBytes = 5L * 1024 * 1024;

        private readonly UserProfileFactory<UserPhotoOperationContract, UserPhotoContract> _photoFactory;
        private readonly UserProfileFactory<UserProfileContract, UserProfileContract> _profileFactory;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ProfilePhotoController> _logger;

        public ProfilePhotoController(
            UserProfileFactory<UserPhotoOperationContract, UserPhotoContract> photoFactory,
            UserProfileFactory<UserProfileContract, UserProfileContract> profileFactory,
            IWebHostEnvironment environment,
            ILogger<ProfilePhotoController> logger)
        {
            _photoFactory = photoFactory;
            _profileFactory = profileFactory;
            _environment = environment;
            _logger = logger;
        }

        /// <summary>
        /// Stores a photo before an account exists, so the signup request can send its url
        /// in profilePictureUrl. The file is not linked to a user until signup uses the url.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("Profile/Photo")]
        [RequestSizeLimit(MaxPhotoSizeBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxPhotoSizeBytes)]
        public async Task<IActionResult> UploadUnlinked(IFormFile? file, CancellationToken cancellationToken = default)
        {
            var error = CheckFile(file, out var extension);
            if (error != null)
                return BadRequest(new { message = error });

            var webRootPath = WebRootPath();

            var (relativePath, sizeBytes) = await ProfilePhotoStorage.SaveAsync(
                file!.OpenReadStream(),
                file.FileName,
                webRootPath,
                Guid.NewGuid(),
                cancellationToken);

            return Ok(new { profilePictureUrl = relativePath, sizeBytes });
        }

        /// <summary>Uploads or replaces the photo of an existing user (teacher, student or parent).</summary>
        [HttpPost("User/{userId:guid}/Photo")]
        [RequestSizeLimit(MaxPhotoSizeBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxPhotoSizeBytes)]
        public async Task<IActionResult> UploadForUser(
            Guid userId,
            IFormFile? file,
            CancellationToken cancellationToken = default)
        {
            // A user may change his own photo; a teacher may change anybody's.
            // A student's token carries his student-profile id, so the id in the route may be
            // either a user id or that profile id: resolve it before checking and saving.
            var guard = HttpContext.Guard();
            var ownerId = await guard.ResolveUserIdAsync(userId);
            // The caller's own id may be a profile id (students and parents) while the route
            // carries his user id, so compare the resolved owner with the resolved caller too.
            var callerUserId = await guard.ResolveUserIdAsync(guard.CallerId);
            if (!guard.IsTeacher && !guard.IsSelfUser(userId) && !guard.IsSelfUser(ownerId) && ownerId != callerUserId)
                return Forbid();
            if (ownerId == Guid.Empty)
                return BadRequest(new { message = "the user is not found" });

            var error = CheckFile(file, out _);
            if (error != null)
                return BadRequest(new { message = error });

            var webRootPath = WebRootPath();

            var (relativePath, sizeBytes) = await ProfilePhotoStorage.SaveAsync(
                file!.OpenReadStream(),
                file.FileName,
                webRootPath,
                ownerId,
                cancellationToken);

            try
            {
                var service = _photoFactory.Build();

                var saved = await service.SetPhotoAsync(new UserPhotoOperationContract
                {
                    UserId = ownerId,
                    ProfilePictureUrl = relativePath
                });

                ProfilePhotoStorage.Delete(saved.PreviousProfilePictureUrl, webRootPath);

                return Ok(new
                {
                    userId = saved.UserId,
                    profilePictureUrl = saved.ProfilePictureUrl,
                    sizeBytes
                });
            }
            catch
            {
                ProfilePhotoStorage.Delete(relativePath, webRootPath);
                _logger.LogWarning("profile photo for user {UserId} was rolled back", ownerId);
                throw;
            }
        }

        /// <summary>Reads one user (any role) with the photo url, if it has one.</summary>
        [HttpGet("User/{userId:guid}")]
        public async Task<IActionResult> Read(Guid userId)
        {
            var guard = HttpContext.Guard();
            var ownerId = await guard.ResolveUserIdAsync(userId);
            var callerUserId = await guard.ResolveUserIdAsync(guard.CallerId);
            if (!guard.IsTeacher && !guard.IsSelfUser(userId) && !guard.IsSelfUser(ownerId) && ownerId != callerUserId)
                return Forbid();
            if (ownerId == Guid.Empty)
                return BadRequest(new { message = "the user is not found" });

            var service = _profileFactory.Build();
            var user = await service.ReadByIdAsync(ownerId);
            return Ok(user);
        }

        private static string? CheckFile(IFormFile? file, out string extension)
        {
            extension = string.Empty;

            if (file == null || file.Length == 0)
                return "choose a photo first";

            extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(extension) || !ProfilePhotoStorage.AllowedExtensions.Contains(extension))
                return $"photo type {extension} is not allowed, use jpg, jpeg, png or webp";

            return null;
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
