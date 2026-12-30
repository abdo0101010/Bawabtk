namespace CleanArchitecture.Service.Platform
{
    /// <summary>
    /// The handful of platform settings the admin can change, kept in memory so the rest of the
    /// code reads them without a database round trip. Loaded from the PlatformSettings table at
    /// startup and updated whenever the admin saves. Never holds a secret.
    /// </summary>
    public static class PlatformSettingsProvider
    {
        public const int DefaultSubscriptionMonths = 6;
        public const string DefaultRefundPolicyText =
            "تقدر تطلب استرداد مبلغ الاشتراك خلال 7 أيام من الدفع، بشرط ما تكونش شفت أكتر من 20% من دروس الكورس. بعد 7 أيام أو تجاوز النسبة دي، المبلغ مش بيسترد.";
        public const string DefaultSupportEmail = "bawabtkplatform@gmail.com";

        public static int SubscriptionDurationMonths { get; private set; } = DefaultSubscriptionMonths;
        public static string RefundPolicyText { get; private set; } = DefaultRefundPolicyText;
        public static string SupportEmail { get; private set; } = DefaultSupportEmail;
        public static bool RegistrationsOpen { get; private set; } = true;

        public static void Load(int subscriptionMonths, string? refundText, string? supportEmail, bool registrationsOpen)
        {
            if (subscriptionMonths > 0)
                SubscriptionDurationMonths = subscriptionMonths;

            if (!string.IsNullOrWhiteSpace(refundText))
                RefundPolicyText = refundText!;

            if (!string.IsNullOrWhiteSpace(supportEmail))
                SupportEmail = supportEmail!;

            RegistrationsOpen = registrationsOpen;
        }
    }
}
