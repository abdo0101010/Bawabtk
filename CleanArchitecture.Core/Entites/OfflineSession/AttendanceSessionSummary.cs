namespace CleanArchitecture.Core.Entites.OfflineSession
{
    /// <summary>One attendance session as the scanner page's session picker needs it.</summary>
    public class AttendanceSessionSummary
    {
        /// <summary>The OfflineSession id, the value POST /Attendance/Scan takes as sessionId.</summary>
        public Guid SessionId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string CenterName { get; set; } = string.Empty;
        public string? RoomNumber { get; set; }
        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }
        /// <summary>Scheduled | ActiveScanning | Closed</summary>
        public string Status { get; set; } = string.Empty;
        public int PresentCount { get; set; }
        public int LateCount { get; set; }
        public int AbsentCount { get; set; }
        /// <summary>False once the session is closed.</summary>
        public bool IsOpen { get; set; }
    }
}
