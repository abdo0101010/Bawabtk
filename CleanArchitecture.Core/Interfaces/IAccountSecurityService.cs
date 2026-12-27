using CleanArchitecture.Core.Entites.Users;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// Password reset and refresh tokens. Kept apart from the login endpoint, whose files are
    /// not part of this work, so a refresh token is issued from its own endpoint right after login.
    /// </summary>
    public interface IAccountSecurityService
    {
        Task<PasswordResetRequestResult> RequestPasswordResetAsync(string emailOrPhone);

        Task ConfirmPasswordResetAsync(string emailOrPhone, string code, string newPassword);

        Task<TokenPairResult> IssueRefreshTokenAsync(Guid callerUserGuid, string? createdByIp);

        Task<TokenPairResult> RefreshAsync(string refreshToken, string? createdByIp);

        Task RevokeRefreshTokenAsync(Guid callerUserGuid, string refreshToken);
    }
}
