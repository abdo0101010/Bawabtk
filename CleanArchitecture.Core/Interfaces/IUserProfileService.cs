namespace CleanArchitecture.Core.Interfaces
{
    public interface IUserProfileService<TRequest, TResponse>
    {
        ValueTask<TResponse> SetPhotoAsync(TRequest request);
        ValueTask<TResponse> ReadByIdAsync(Guid userId);
    }
}
