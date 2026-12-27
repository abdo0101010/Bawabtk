using huzcodes.Extensions.Exceptions;
using System.Net;

namespace CleanArchitecture.Service.Security
{
    /// <summary>
    /// One rule for every password the API accepts. The wording matches what the signup screen
    /// already shows in Arabic, so a rejected password reads the same from the screen and the API.
    /// </summary>
    public static class PasswordPolicy
    {
        public const int MinLength = 8;

        // The handful people pick first. Long enough to pass the length rule, still worthless.
        private static readonly string[] TooCommon =
        {
            "12345678", "123456789", "1234567890", "password", "passw0rd", "11111111",
            "00000000", "qwerty123", "admin123", "iloveyou", "0100000000"
        };

        public static void Ensure(string? password)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ResultException("لازم تكتب كلمة السر", (int)HttpStatusCode.BadRequest);

            if (password.Length < MinLength)
                throw new ResultException($"كلمة السر لازم تكون {MinLength} حروف أو أرقام على الأقل", (int)HttpStatusCode.BadRequest);

            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                throw new ResultException("كلمة السر لازم تحتوي على حرف ورقم على الأقل", (int)HttpStatusCode.BadRequest);

            if (TooCommon.Contains(password.Trim().ToLowerInvariant()))
                throw new ResultException("كلمة السر دي سهلة، اختار كلمة أقوى", (int)HttpStatusCode.BadRequest);
        }
    }
}
