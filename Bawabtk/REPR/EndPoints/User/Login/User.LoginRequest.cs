using System.ComponentModel.DataAnnotations;

namespace Bawabtk.REPR.EndPoints.User.Login
{
    public class UserRequest
    {

        // Accepts an email or a phone number: a student can be registered without an email.
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        // The role the person picked on the sign-in screen: a number, an English name or the
        // Arabic label. When it is sent and does not match the account, the login is refused.
        public System.Text.Json.JsonElement? Role { get; set; }

    }
}
