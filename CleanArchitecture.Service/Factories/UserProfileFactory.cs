using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Services.UserProfile;
using huzcodes.Persistence.Interfaces.Repositories;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Factories
{
    public class UserProfileFactory<TRequest, TResponse>(IRepository<UserEntity> userRepo)
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;

        public IUserProfileService<TRequest, TResponse> Build()
        {
            return new UserProfileService<TRequest, TResponse>(_userRepo);
        }
    }
}
