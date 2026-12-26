using System;
using System.Collections.Generic;
using System.Text;

namespace CleanArchitecture.Shared.Contract.Student
{
    public class StudentContract
    {
        public Guid StudentUserGuid { get; set; }      // _UserId
        public Guid StudentProfileGuid { get; set; }   // _StudentProfileId
        public Guid ParentProfileGuid { get; set; }    // _ParentProfileId
        public string StudentName { get; set; } = string.Empty;
        public string UnifiedBarcode { get; set; } = string.Empty; 
        public string GradeLevel { get; set; } = string.Empty;
        public string? ProfilePictureUrl { get; set; }
        public string Message { get; set; } = string.Empty;
        // Shown on the student's own profile page.
        public DateTimeOffset JoinedOn { get; set; }
        public string? ParentWhatsAppNumber { get; set; }
    }
}
    

