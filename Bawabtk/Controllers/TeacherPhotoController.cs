using CleanArchitecture.Core.Interfaces;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// The teacher's photo. One file per teacher, stored under wwwroot/uploads/teachers, and the
    /// URL is written on his user row so every read that already returns the teacher can show it.
    /// </summary>
    [ApiController]
    public class TeacherPhotoController(
        IRepository<UserEntity> userRepo,
        IAccessGuard accessGuard,
        IWebHostEnvironment environment,
        ILogger<TeacherPhotoController> logger) : ControllerBase
    {
        /// <summary>2 MB: a portrait, not a gallery photo.</summary>
        private const long MaxBytes = 2 * 1024 * 1024;

        private const string Folder = "uploads/teachers";

        [HttpPost(Route.TeacherPhotoRoutes.Photo)]
        [Authorize(Roles = "Teacher,SuperAdmin")]
        [RequestSizeLimit(MaxBytes + 1024)]
        public async Task<IActionResult> Upload([FromForm] IFormFile? file, [FromQuery] Guid? teacherUserId)
        {
            if (file == null || file.Length == 0)
                throw new ResultException("اختار صورة الأول", (int)HttpStatusCode.BadRequest);

            if (file.Length > MaxBytes)
                throw new ResultException("الصورة كبيرة، أقصى حجم ٢ ميجابايت", (int)HttpStatusCode.BadRequest);

            var user = await ResolveTargetAsync(teacherUserId);

            // The extension comes from the bytes, never from the name the browser sent.
            var extension = await DetectImageExtensionAsync(file);

            if (extension == null)
                throw new ResultException("الملف لازم يكون صورة JPG أو PNG أو WEBP", (int)HttpStatusCode.BadRequest);

            var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), Folder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(folder);

            var fileName = user._UserId.ToString("N") + extension;
            var fullPath = Path.Combine(folder, fileName);

            await using (var stream = System.IO.File.Create(fullPath))
                await file.CopyToAsync(stream);

            // A teacher who changes from jpg to png should not leave the old file behind.
            foreach (var other in Directory.GetFiles(folder, user._UserId.ToString("N") + ".*"))
            {
                if (!string.Equals(other, fullPath, StringComparison.OrdinalIgnoreCase))
                    System.IO.File.Delete(other);
            }

            var url = "/" + Folder + "/" + fileName;

            user.ProfilePictureUrl = url;
            user.ModifiedBy = accessGuard.CallerId;
            user.ModifiedOn = DateTimeOffset.Now;
            await userRepo.UpdateAsync(user);

            logger.LogInformation("Teacher photo stored for {UserId} at {Url}", user._UserId, url);

            return Ok(new TeacherPhotoResponse { PhotoUrl = url });
        }

        [HttpDelete(Route.TeacherPhotoRoutes.Photo)]
        [Authorize(Roles = "Teacher,SuperAdmin")]
        public async Task<IActionResult> Remove([FromQuery] Guid? teacherUserId)
        {
            var user = await ResolveTargetAsync(teacherUserId);

            var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), Folder.Replace('/', Path.DirectorySeparatorChar));

            if (Directory.Exists(folder))
            {
                foreach (var path in Directory.GetFiles(folder, user._UserId.ToString("N") + ".*"))
                    System.IO.File.Delete(path);
            }

            user.ProfilePictureUrl = null;
            user.ModifiedBy = accessGuard.CallerId;
            user.ModifiedOn = DateTimeOffset.Now;
            await userRepo.UpdateAsync(user);

            return Ok(new TeacherPhotoResponse { PhotoUrl = null });
        }

        /// <summary>
        /// The signed-in teacher himself, or the teacher the admin named. A student or parent id in
        /// the token is resolved to its user row the same way the rest of the API does it.
        /// </summary>
        private async Task<UserEntity> ResolveTargetAsync(Guid? teacherUserId)
        {
            var caller = await userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(accessGuard.CallerId));

            if (caller == null)
                throw new ResultException("الحساب مش موجود", (int)HttpStatusCode.Unauthorized);

            if (caller.Role == CleanArchitecture.Core.Entites.Enums.UserRole.Teacher)
                return caller;

            if (caller.Role != CleanArchitecture.Core.Entites.Enums.UserRole.SuperAdmin)
                throw new ResultException("الصورة دي للمعلمين بس", (int)HttpStatusCode.Forbidden);

            if (teacherUserId == null || teacherUserId == Guid.Empty)
                throw new ResultException("حدد المعلم الأول", (int)HttpStatusCode.BadRequest);

            var teacher = await userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(teacherUserId.Value));

            if (teacher == null || teacher.Role != CleanArchitecture.Core.Entites.Enums.UserRole.Teacher)
                throw new ResultException("المعلم مش موجود", (int)HttpStatusCode.NotFound);

            return teacher;
        }

        private static async Task<string?> DetectImageExtensionAsync(IFormFile file)
        {
            var head = new byte[12];

            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(head.AsMemory(0, head.Length));

            if (read >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
                return ".jpg";

            if (read >= 8 && head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47
                && head[4] == 0x0D && head[5] == 0x0A && head[6] == 0x1A && head[7] == 0x0A)
                return ".png";

            if (read >= 12
                && head[0] == 0x52 && head[1] == 0x49 && head[2] == 0x46 && head[3] == 0x46
                && head[8] == 0x57 && head[9] == 0x45 && head[10] == 0x42 && head[11] == 0x50)
                return ".webp";

            return null;
        }
    }

    public class TeacherPhotoResponse
    {
        /// <summary>A path the app can render as-is, or null when there is no photo.</summary>
        public string? PhotoUrl { get; set; }
    }
}
