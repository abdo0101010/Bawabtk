namespace CleanArchitecture.Core.Interfaces
{
    public interface ICurrentUser
    {
        bool IsAuthenticated { get; }
        Guid Id { get; }
        string Role { get; }
    }
}
