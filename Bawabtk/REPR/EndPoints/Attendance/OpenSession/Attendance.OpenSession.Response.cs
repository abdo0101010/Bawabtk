using System;

namespace Bawabtk.REPR.EndPoints.Attendance.OpenSession
{
    public class OpenSessionResponse
    {
        public Guid SessionId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CenterName { get; set; } = string.Empty;
        public string? RoomNumber { get; set; }
        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public int PresentCount { get; set; }
        public int LateCount { get; set; }
        public int AbsentCount { get; set; }
        public bool IsOpen { get; set; }
    }
}
