using CleanArchitecture.Core.Entites.Courses.Results;
using static CleanArchitecture.Core.Entites.Enums;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Persistence.Interfaces.Repositories;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using LessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using ModuleEntity = CleanArchitecture.Core.Entites.CourseModules.CourseModule;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Services.Course
{
    /// <summary>
    /// The catalogue a visitor sees before he has an account: published courses only, with the
    /// lesson count and the instructor's name, and a grade filter that matches how the courses store it.
    /// </summary>
    public class PublicCatalogService(
        IRepository<CourseEntity> courseRepo,
        IRepository<ModuleEntity> moduleRepo,
        IRepository<LessonEntity> lessonRepo,
        IRepository<UserEntity> userRepo,
        IRepository<CleanArchitecture.Core.Entites.Student.StudentProfile> studentProfileRepo) : IPublicCatalogService
    {
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<ModuleEntity> _moduleRepo = moduleRepo;
        private readonly IRepository<LessonEntity> _lessonRepo = lessonRepo;
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.Student.StudentProfile> _studentProfileRepo = studentProfileRepo;

        public async Task<List<PublicCourseSummary>> ReadCoursesAsync(string? gradeLevel, CancellationToken cancellationToken = default)
        {
            var courses = await _courseRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.PublishedCoursesSpecification());

            if (!string.IsNullOrWhiteSpace(gradeLevel))
            {
                var wanted = Normalize(gradeLevel);
                courses = courses.Where(c => Normalize(c.GradeLevel) == wanted).ToList();
            }

            return await BuildSummariesAsync(courses);
        }

        public async Task<PublicCourseSummary?> ReadCourseAsync(Guid courseId, CancellationToken cancellationToken = default)
        {
            if (courseId == Guid.Empty)
                return null;

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.PublishedCourseByIdSpecification(courseId));

            if (course == null)
                return null;

            var summaries = await BuildSummariesAsync(new List<CourseEntity> { course });

            return summaries.FirstOrDefault();
        }

        public async Task<PublicCourseDetail?> ReadCourseDetailAsync(Guid courseId, CancellationToken cancellationToken = default)
        {
            if (courseId == Guid.Empty)
                return null;

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.PublishedCourseByIdSpecification(courseId));

            if (course == null)
                return null;

            var summaries = await BuildSummariesAsync(new List<CourseEntity> { course });
            var summary = summaries.FirstOrDefault();

            if (summary == null)
                return null;

            var modules = await _moduleRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByCourseIdsSpecification(new[] { course.Id }));

            var moduleIds = modules.Select(m => m.Id).ToArray();

            var lessons = moduleIds.Length == 0
                ? new List<LessonEntity>()
                : await _lessonRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByModuleIdsSpecification(moduleIds));

            var detail = new PublicCourseDetail { Course = summary };

            if (modules.Count == 0)
            {
                // Nothing to group under: a flat list with no module wrapper, not an invented module.
                detail.Lessons = lessons
                    .OrderBy(l => l.SortOrder)
                    .Select(MapLesson)
                    .ToList();

                return detail;
            }

            detail.Modules = modules
                .OrderBy(m => m.SortOrder)
                .Select(module => new PublicModule
                {
                    Title = module.Title,
                    Order = module.SortOrder,
                    Lessons = lessons
                        .Where(l => l.ModuleId == module.Id)
                        .OrderBy(l => l.SortOrder)
                        .Select(MapLesson)
                        .ToList()
                })
                .ToList();

            return detail;
        }

        private static PublicLesson MapLesson(LessonEntity lesson) => new()
        {
            Title = lesson.Title,
            Order = lesson.SortOrder,
            DurationMinutes = lesson.DurationInMinutes,
            DurationSeconds = lesson.DurationSeconds,
            IsFreePreview = lesson.IsFreePreview
        };

        public async Task<PublicStats> ReadStatsAsync(CancellationToken cancellationToken = default)
        {
            var publishedCourses = await _courseRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.PublishedCoursesSpecification());

            var courseIds = publishedCourses.Select(c => c.Id).ToArray();

            var modules = courseIds.Length == 0
                ? new List<ModuleEntity>()
                : await _moduleRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByCourseIdsSpecification(courseIds));

            var moduleIds = modules.Select(m => m.Id).ToArray();

            var lessons = moduleIds.Length == 0
                ? new List<LessonEntity>()
                : await _lessonRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByModuleIdsSpecification(moduleIds));

            // Counted from the student profiles, the same rows the teacher dashboard lists. Counting
            // user rows here made the public number drift one higher every time a delete left a user
            // behind, and it disagreed with what the dashboard showed.
            var students = await _studentProfileRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadSpecefication());

            var teachers = await _userRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByRoleSpecification(CleanArchitecture.Core.Entites.Enums.UserRole.Teacher));

            return new PublicStats
            {
                PublishedCourses = publishedCourses.Count,
                Students = students.Count,
                Teachers = teachers.Count,
                Lessons = lessons.Count
            };
        }

        private async Task<List<PublicCourseSummary>> BuildSummariesAsync(List<CourseEntity> courses)
        {
            if (courses.Count == 0)
                return new List<PublicCourseSummary>();

            var courseIds = courses.Select(c => c.Id).ToArray();

            var modules = await _moduleRepo.ListAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByCourseIdsSpecification(courseIds));

            var moduleIds = modules.Select(m => m.Id).ToArray();

            var lessons = moduleIds.Length == 0
                ? new List<LessonEntity>()
                : await _lessonRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByModuleIdsSpecification(moduleIds));

            var teacherIds = courses.Select(c => c.TeacherId).Distinct().ToArray();

            var teachers = teacherIds.Length == 0
                ? new List<UserEntity>()
                : await _userRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdsSpecification(teacherIds));

            var lessonsByModule = lessons.GroupBy(l => l.ModuleId).ToDictionary(g => g.Key, g => g.Count());

            return courses.Select(course =>
            {
                var lessonCount = modules
                    .Where(m => m.CourseId == course.Id)
                    .Sum(m => lessonsByModule.TryGetValue(m.Id, out var count) ? count : 0);

                var teacher = teachers.FirstOrDefault(t => t.Id == course.TeacherId);

                return new PublicCourseSummary
                {
                    CourseId = course._CourseId,
                    Title = course.Title,
                    Description = course.Description,
                    ThumbnailUrl = course.ThumbnailUrl,
                    CourseType = course.CourseType.ToString(),
                    Price = course.Price,
                    GradeLevel = course.GradeLevel,
                    LessonCount = lessonCount,
                    InstructorName = teacher?.FullName ?? string.Empty,
                    InstructorPhotoUrl = teacher?.ProfilePictureUrl
                };
            }).ToList();
        }

        /// <summary>
        /// "الصف الأول الثانوي", "الصف الاول الثانوى" and " الصف الأول الثانوي " are one grade.
        /// Alef and yaa are written both ways in Arabic, and the grade list is typed by hand.
        /// </summary>
        private static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var text = value.Trim()
                .Replace('أ', 'ا')
                .Replace('إ', 'ا')
                .Replace('آ', 'ا')
                .Replace('ى', 'ي')
                .Replace('ة', 'ه');

            return string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
