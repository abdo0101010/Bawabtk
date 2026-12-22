using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Progress.Specification
{
    /// <summary>Every progress row of one student, with the lesson it belongs to.</summary>
    public class ReadByStudentIdSpecification : Specification<LessonProgress>
    {
        public ReadByStudentIdSpecification(int studentId)
        {
            Query.Where(p => p.StudentId == studentId).Include(p => p.Lesson);
        }
    }
}
