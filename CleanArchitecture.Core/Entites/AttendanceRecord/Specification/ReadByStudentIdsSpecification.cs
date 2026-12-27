using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.AttendanceRecord.Specification
{
    public class ReadByStudentIdsSpecification : Specification<AttendanceRecord>
    {
        public ReadByStudentIdsSpecification(int[] studentIds)
        {
            Query.Where(a => studentIds.Contains(a.StudentId));
        }
    }
}
