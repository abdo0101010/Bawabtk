using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.AttendanceRecord.Specification
{
    public class ReadByStudentSinceSpecification : Specification<AttendanceRecord>
    {
        public ReadByStudentSinceSpecification(int studentId, DateTimeOffset since)
        {
            Query.Where(a => a.StudentId == studentId && a.CreatedOn >= since)
                 .Include(a => a.Session);
        }
    }
}
