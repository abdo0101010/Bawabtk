using Ardalis.Specification;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanArchitecture.Core.Entites.AttendanceRecord.Specification
{
    /// <summary>
    /// Attendance rows for a set of sessions, newest scan first, with the session (and its course)
    /// and the student (and his user row) loaded so the log can be built in one pass.
    /// </summary>
    public class ReadForLogSpecification : Specification<AttendanceRecord>
    {
        public ReadForLogSpecification(IEnumerable<int> sessionIds)
        {
            var ids = sessionIds?.Distinct().ToArray() ?? Array.Empty<int>();

            Query.Where(a => ids.Contains(a.SessionId))
                 .Include(a => a.Session).ThenInclude(s => s.Course)
                 .Include(a => a.Student).ThenInclude(s => s.User)
                 .OrderByDescending(a => a.ScannedAt);
        }
    }
}
