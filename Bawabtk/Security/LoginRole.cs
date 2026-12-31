using CleanArchitecture.Core.Entites;
using System.Text.Json;

namespace Bawabtk.Security
{
    /// <summary>
    /// The role the person picked on the sign-in screen, so a teacher account cannot walk in
    /// through the student door. Accepts the role number, the English name or the Arabic label.
    /// </summary>
    public static class LoginRole
    {
        public static Enums.UserRole? Parse(JsonElement? value)
        {
            if (value == null)
                return null;

            var element = value.Value;

            if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var number))
                return number is >= 1 and <= 5 ? (Enums.UserRole)number : null;

            if (element.ValueKind != JsonValueKind.String)
                return null;

            var text = (element.GetString() ?? string.Empty).Trim().ToLowerInvariant();

            return text switch
            {
                "1" or "teacher" or "معلم" or "مدرس" or "معلم / إدارة" or "معلم/إدارة" => Enums.UserRole.Teacher,
                "2" or "assistant" or "مساعد" => Enums.UserRole.Assistant,
                "3" or "student" or "طالب" => Enums.UserRole.Student,
                "4" or "parent" or "ولي أمر" or "ولي امر" => Enums.UserRole.Parent,
                "5" or "superadmin" or "super admin" or "admin" or "أدمن" or "ادمن" or "إدارة" or "ادارة" => Enums.UserRole.SuperAdmin,
                _ => null
            };
        }

        /// <summary>
        /// The sign-in screen has three tabs. "معلم / إدارة" is one door for the whole staff side:
        /// a teacher, an assistant or the platform admin all come in through it. The other two
        /// tabs are exact.
        /// </summary>
        public static bool Matches(Enums.UserRole requested, Enums.UserRole actual)
            => requested switch
            {
                Enums.UserRole.Teacher => actual is Enums.UserRole.Teacher
                    or Enums.UserRole.Assistant
                    or Enums.UserRole.SuperAdmin,
                _ => requested == actual
            };

        public static string MismatchMessage(Enums.UserRole actual) => actual switch
        {
            Enums.UserRole.Teacher => "الحساب ده حساب معلم، اختار معلم من فوق",
            Enums.UserRole.Assistant => "الحساب ده حساب مساعد، اختار معلم من فوق",
            Enums.UserRole.Student => "الحساب ده حساب طالب، اختار طالب من فوق",
            Enums.UserRole.Parent => "الحساب ده حساب ولي أمر، اختار ولي أمر من فوق",
            Enums.UserRole.SuperAdmin => "الحساب ده حساب إدارة، اختار معلم / إدارة من فوق",
            _ => "نوع الحساب مش مطابق للي اخترته"
        };
    }
}
