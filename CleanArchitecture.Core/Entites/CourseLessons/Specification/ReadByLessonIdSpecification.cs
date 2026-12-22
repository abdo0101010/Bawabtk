using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.CourseLessons.Specification
{
    public class ReadByLessonIdSpecification : Specification<LessonAttachment>
    {
        public ReadByLessonIdSpecification(int lessonId)
        {
            Query.Where(a => a.LessonId == lessonId).OrderBy(a => a.Id);
        }
    }
}
