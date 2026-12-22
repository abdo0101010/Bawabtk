using System.ComponentModel.DataAnnotations;

namespace Bawabtk.REPR.EndPoints.User.Login
{
    public class UserRequest
    {

        // Accepts an email or a phone number: a student can be registered without an email.
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

    }
}
