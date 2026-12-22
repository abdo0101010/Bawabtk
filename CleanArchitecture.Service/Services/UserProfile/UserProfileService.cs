using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.UserProfileImplemention;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using System.Net;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Services.UserProfile
{
    public class UserProfileService<TRequest, TResponse>(IRepository<UserEntity> userRepo) : IUserProfileService<TRequest, TResponse>
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;

        public async ValueTask<TResponse> SetPhotoAsync(TRequest request)
        {
            var oContract = request as UserPhotoOperationContract;
            if (oContract == null)
                throw new ResultException("cannot send null request", (int)HttpStatusCode.BadRequest);

            if (oContract.UserId == Guid.Empty)
                throw new ResultException("user id is required", (int)HttpStatusCode.BadRequest);

            if (string.IsNullOrWhiteSpace(oContract.ProfilePictureUrl))
                throw new ResultException("the photo was not stored", (int)HttpStatusCode.BadRequest);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(oContract.UserId));

            if (user == null)
                throw new ResultException("the user is not found", (int)HttpStatusCode.NotFound);

            var previous = user.ProfilePictureUrl;

            user.ProfilePictureUrl = oContract.ProfilePictureUrl;
            user.ModifiedBy = user._UserId;
            user.ModifiedOn = DateTimeOffset.Now;

            await _userRepo.UpdateAsync(user);

            var oResult = new UserPhotoContract
            {
                UserId = user._UserId,
                ProfilePictureUrl = user.ProfilePictureUrl,
                PreviousProfilePictureUrl = previous
            };

            return oResult as dynamic;
        }

        public async ValueTask<TResponse> ReadByIdAsync(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new ResultException("user id is required", (int)HttpStatusCode.BadRequest);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(userId));

            if (user == null)
                throw new ResultException("the user is not found", (int)HttpStatusCode.NotFound);

            var oResult = new UserProfileContract
            {
                UserId = user._UserId,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Email = user.Email,
                Role = user.Role,
                ProfilePictureUrl = user.ProfilePictureUrl
            };

            return oResult as dynamic;
        }
    }
}
