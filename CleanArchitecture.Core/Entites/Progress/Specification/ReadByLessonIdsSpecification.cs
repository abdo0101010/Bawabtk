using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Progress.Specification
{
    /// <summary>The progress rows of a set of lessons, for the teacher's course page.</summary>
    public class ReadByLessonIdsSpecification : Specification<LessonProgress>
    {
        public ReadByLessonIdsSpecification(int[] lessonIds)
        {
            Query.Where(p => lessonIds.Contains(p.LessonId))
                 .Include(p => p.Student)
                 .ThenInclude(s => s.User);
        }
    }
}
