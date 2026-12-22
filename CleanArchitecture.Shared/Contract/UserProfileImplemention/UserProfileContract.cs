using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Shared.Contract.UserProfileImplemention
{
    public class UserProfileContract
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }
        public UserRole Role { get; set; }
        public string? ProfilePictureUrl { get; set; }
    }
}
