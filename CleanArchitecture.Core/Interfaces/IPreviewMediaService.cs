using CleanArchitecture.Core.Entites.Courses.Results;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// The free preview of a course: one lesson the teacher marked, played through an address that
    /// is signed, short-lived and tied to the viewer. Only media uploaded to the platform can be
    /// previewed - an external video link is refused rather than handed out.
    /// </summary>
    public interface IPreviewMediaService
    {
        /// <summary>
        /// Issues the address. clientKey is the caller's address as the server sees it; it is mixed
        /// into the signature so a copied address does not play somewhere else.
        /// </summary>
        Task<PreviewLink> CreatePreviewLinkAsync(Guid courseId, string publicBaseUrl, string clientKey, CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks the address against the caller: signature, expiry, the cookie issued with it and
        /// the caller's own address. A carrier that changes the client's IP lands on "expired", which
        /// the screen answers by asking for a new address.
        /// </summary>
        Task<PreviewStreamOutcome> ResolveAsync(string token, string webRootPath, string clientKey, string? sessionCookie, string? previousSessionCookie, CancellationToken cancellationToken = default);
    }
}
