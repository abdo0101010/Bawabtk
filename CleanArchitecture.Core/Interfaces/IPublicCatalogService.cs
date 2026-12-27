using CleanArchitecture.Core.Entites.Courses.Results;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>Read-only course catalogue for visitors who have no account yet.</summary>
    public interface IPublicCatalogService
    {
        Task<List<PublicCourseSummary>> ReadCoursesAsync(string? gradeLevel, CancellationToken cancellationToken = default);

        Task<PublicCourseSummary?> ReadCourseAsync(Guid courseId, CancellationToken cancellationToken = default);
    }
}
