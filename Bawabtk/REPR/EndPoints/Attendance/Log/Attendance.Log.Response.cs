using System;
using System.Collections.Generic;

namespace Bawabtk.REPR.EndPoints.Attendance.Log
{
    public class AttendanceLogResponse
    {
        /// <summary>Today as yyyy-MM-dd, in the server's local time.</summary>
        public string Today { get; set; } = string.Empty;

        /// <summary>Students marked present today across this teacher's sessions.</summary>
        public int TodayPresentCount { get; set; }

        /// <summary>Students marked late today, shown next to the present count.</summary>
        public int TodayLateCount { get; set; }

        public List<AttendanceLogRow> Records { get; set; } = new();
    }

    public class AttendanceLogRow
    {
        public Guid AttendanceId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public Guid StudentProfileGuid { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public Guid SessionId { get; set; }
        public string SessionTitle { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public DateTimeOffset? ScannedAt { get; set; }
        public string Date { get; set; } = string.Empty;
        public string Time { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
