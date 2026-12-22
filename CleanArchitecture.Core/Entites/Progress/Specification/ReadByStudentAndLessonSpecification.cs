using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Progress.Specification
{
    public class ReadByStudentAndLessonSpecification : SingleResultSpecification<LessonProgress>
    {
        public ReadByStudentAndLessonSpecification(int studentId, int lessonId)
        {
            Query.Where(p => p.StudentId == studentId && p.LessonId == lessonId);
        }
    }
}
