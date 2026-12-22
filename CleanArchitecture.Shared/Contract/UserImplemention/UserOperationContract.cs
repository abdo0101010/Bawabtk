using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace CleanArchitecture.Shared.Contract.UserImplemention
{
    public class UserOperationContract
    {
        // Holds an email or a phone number; a student may have signed up with a phone only.
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

    }
}
