
namespace CleanArchitecture.Shared.Contract.Student
{
    public class StudentOperationContract
    {

        public string StudentFullName { get; set; } = string.Empty;
        public string StudentPhoneNumber { get; set; } = string.Empty;
        public string? StudentEmail { get; set; }
        public string Password { get; set; } = string.Empty;
        public string GradeLevel { get; set; } = string.Empty;
        public string? SchoolName { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string ParentFullName { get; set; } = string.Empty;
        public string ParentWhatsAppNumber { get; set; } = string.Empty;

        /// <summary>Set by the parent himself at signup. Required when the parent account is new.</summary>
        public string? ParentPassword { get; set; }

        /// <summary>Optional: where a parent's password reset code is sent.</summary>
        public string? ParentEmail { get; set; }
        public string RelationType { get; set; } = "الأب";
        public string? ParentJobTitle { get; set; }
        public string? Address { get; set; }
    }
}
