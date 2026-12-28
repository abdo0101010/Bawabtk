using System;
using System.Collections.Generic;

namespace CleanArchitecture.Core.Entites.AttendanceRecord.Results
{
    /// <summary>
    /// One row of the real attendance log: who was recorded, on which session, and when.
    /// Built from AttendanceRecords, never from the notification log.
    /// </summary>
    public class AttendanceLogEntry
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

    /// <summary>The attendance log for one teacher, plus how many students are marked present today.</summary>
    public class AttendanceLog
    {
        public string Today { get; set; } = string.Empty;
        public int TodayPresentCount { get; set; }
        public int TodayLateCount { get; set; }
        public List<AttendanceLogEntry> Records { get; set; } = new();
    }
}
