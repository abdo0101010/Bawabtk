using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.AttendanceRecord.Specification
{
    /// <summary>The attendance rows of a set of sessions, for the per-session counts.</summary>
    public class ReadBySessionIdsSpecification : Specification<AttendanceRecord>
    {
        public ReadBySessionIdsSpecification(IReadOnlyCollection<int> sessionIds)
        {
            Query.Where(a => sessionIds.Contains(a.SessionId));
        }
    }
}
