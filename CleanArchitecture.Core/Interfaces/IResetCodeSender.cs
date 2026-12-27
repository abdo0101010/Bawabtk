namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// Delivers a short-lived password reset code to the account owner. Email first, then the
    /// WhatsApp webhook when it is configured; a caller never learns which channel was used.
    /// </summary>
    public interface IResetCodeSender
    {
        Task<ResetCodeDelivery> SendAsync(string? email, string? phoneNumber, string fullName, string code, CancellationToken cancellationToken = default);
    }

    public class ResetCodeDelivery
    {
        public bool Sent { get; set; }
        public string Channel { get; set; } = "none";
        public string? Error { get; set; }
    }
}
