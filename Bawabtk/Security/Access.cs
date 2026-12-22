using CleanArchitecture.Core.Interfaces;

namespace Bawabtk.Security
{
    public static class Access
    {
        /// <summary>Resolves the ownership guard for the current request.</summary>
        public static IAccessGuard Guard(this HttpContext context)
            => context.RequestServices.GetRequiredService<IAccessGuard>();
    }
}
