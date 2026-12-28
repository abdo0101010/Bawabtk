using CleanArchitecture.Core.Entites.Courses.Results;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>Read-only course catalogue for visitors who have no account yet.</summary>
    public interface IPublicCatalogService
    {
        Task<List<PublicCourseSummary>> ReadCoursesAsync(string? gradeLevel, CancellationToken cancellationToken = default);

        Task<PublicCourseSummary?> ReadCourseAsync(Guid courseId, CancellationToken cancellationToken = default);

        /// <summary>The course page: the card fields plus its modules and lessons, without any material.</summary>
        Task<PublicCourseDetail?> ReadCourseDetailAsync(Guid courseId, CancellationToken cancellationToken = default);

        /// <summary>Real counts for the homepage: no invented numbers, and zero when there is nothing yet.</summary>
        Task<PublicStats> ReadStatsAsync(CancellationToken cancellationToken = default);
    }
}
