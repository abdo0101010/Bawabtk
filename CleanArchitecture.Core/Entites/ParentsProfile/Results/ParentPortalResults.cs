namespace CleanArchitecture.Core.Entites.ParentsProfile.Results
{
    /// <summary>The parent dashboard: his own account plus one row per linked child.</summary>
    public class ParentPortalOverview
    {
        public Guid ParentProfileGuid { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string WhatsAppNumber { get; set; } = string.Empty;
        /// <summary>True while the account still uses the WhatsApp number as its password.</summary>
        public bool PasswordIsPhoneNumber { get; set; }
        public List<ParentChildSummary> Children { get; set; } = new();
    }

    public class ParentChildSummary
    {
        public Guid StudentProfileGuid { get; set; }
        public Guid StudentUserGuid { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string GradeLevel { get; set; } = string.Empty;
        public string? SchoolName { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string UnifiedBarcode { get; set; } = string.Empty;

        public int AttendancePresent { get; set; }
        public int AttendanceLate { get; set; }
        public int AttendanceAbsent { get; set; }
        public int AttendanceTotal { get; set; }
        /// <summary>Present plus late, as a percentage of the sessions he was recorded in.</summary>
        public int AttendanceRate { get; set; }

        public List<string> Courses { get; set; } = new();
        public List<ParentChildGrade> RecentGrades { get; set; } = new();
    }

    public class ParentChildGrade
    {
        public string ExamTitle { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Score { get; set; }
        public decimal MaxScore { get; set; }
        public DateTimeOffset SubmittedAt { get; set; }
    }
}
