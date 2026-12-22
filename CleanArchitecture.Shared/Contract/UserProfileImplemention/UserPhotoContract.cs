namespace CleanArchitecture.Shared.Contract.UserProfileImplemention
{
    public class UserPhotoOperationContract
    {
        public Guid UserId { get; set; }
        public string ProfilePictureUrl { get; set; } = string.Empty;
    }

    public class UserPhotoContract
    {
        public Guid UserId { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? PreviousProfilePictureUrl { get; set; }
    }
}
