using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Attendance.OpenSession
{
    public class OpenSessionRequest
    {
        /// <summary>The course to open a session for. Required.</summary>
        [FromQuery]
        public Guid CourseId { get; set; }

        /// <summary>The day of the session, yyyy-MM-dd. Empty means today.</summary>
        [FromQuery]
        public string? Date { get; set; }

        /// <summary>Optional session title. Empty means "حصة {course title} - {date}".</summary>
        [FromQuery]
        public string? Title { get; set; }

        [FromQuery]
        public int? CenterId { get; set; }

        [FromQuery]
        public int? RoomId { get; set; }
    }
}
