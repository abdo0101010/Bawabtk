using CleanArchitecture.Core.Entites.ParentsProfile.Results;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>What a signed-in parent can read and change about his own account.</summary>
    public interface IParentPortalService
    {
        Task<ParentPortalOverview> ReadMyChildrenAsync(Guid parentProfileGuid, CancellationToken cancellationToken = default);

        Task ChangeMyPasswordAsync(Guid parentProfileGuid, string currentPassword, string newPassword, CancellationToken cancellationToken = default);
    }
}
