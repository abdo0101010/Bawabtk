namespace CleanArchitecture.Service.Storage
{
    public static class LessonFileStorage
    {
        public static async Task<(string RelativePath, long SizeBytes)> SaveAsync(
            Stream content,
            string originalFileName,
            string webRootPath,
            Guid lessonId,
            CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
            var folder = Path.Combine(webRootPath, "uploads", "lessons", lessonId.ToString("N"));
            Directory.CreateDirectory(folder);

            var storedName = Guid.NewGuid().ToString("N") + extension;
            var fullPath = Path.Combine(folder, storedName);

            await using (var target = File.Create(fullPath))
            {
                await content.CopyToAsync(target, cancellationToken);
            }

            var sizeBytes = new FileInfo(fullPath).Length;
            var relativePath = "/uploads/lessons/" + lessonId.ToString("N") + "/" + storedName;

            return (relativePath, sizeBytes);
        }

        public static void Delete(string storagePath, string webRootPath)
        {
            if (string.IsNullOrWhiteSpace(storagePath))
                return;

            var relative = storagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(webRootPath, relative);

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
    }
}
