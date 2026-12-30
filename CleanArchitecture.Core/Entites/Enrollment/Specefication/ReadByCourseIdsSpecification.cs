using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    /// <summary>Every enrollment of a set of courses, with the student and their user row.</summary>
    public class ReadByCourseIdsSpecification : Specification<Enrollment>
    {
        public ReadByCourseIdsSpecification(List<int> courseIds)
        {
            Query.Where(e => courseIds.Contains(e.CourseId))
                 .Include(e => e.Student)
                 .ThenInclude(s => s.User);
        }
    }
}
