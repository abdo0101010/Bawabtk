using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.CourseLessons.Specification
{
    public class ReadByIdWithCourseSpecification : SingleResultSpecification<CourseLesson>
    {
        public ReadByIdWithCourseSpecification(Guid courseLessonId)
        {
            Query.Where(l => l._LessonId == courseLessonId)
                 .Include(l => l.Module)
                     .ThenInclude(m => m.Course);
        }
    }
}
