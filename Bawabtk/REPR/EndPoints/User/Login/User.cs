using Bawabtk.Security;
using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.UserImplemention;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.User.Login
{
    public class User(BawabtkAuthFactory<UserOperationContract, UserContract> bawabtkAuthFactory) : EndpointsAsync.WithRequest<UserRequest>.WithActionResult<UserResponse>
    {
        private readonly BawabtkAuthFactory<UserOperationContract, UserContract> _bawabtkAuthFactory = bawabtkAuthFactory;

        [HttpPost(Route.userRoutes.Login)]
        public override async Task<ActionResult<UserResponse>> HandleAsync(UserRequest request, CancellationToken cancellationToken = default)
        {
            // What the person picked on the sign-in screen. Sending nothing keeps the old behaviour.
            var requestedRole = LoginRole.Parse(request.Role);

            var service = _bawabtkAuthFactory.BuildAuthService();
            var oContract = new UserOperationContract()
            {
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Password = request.Password
            };
            var oData = await service.Auth(oContract);

            // A teacher account cannot walk in through the student door: the pick must match the
            // account, and a mismatch gets no token at all.
            if (requestedRole.HasValue && !LoginRole.Matches(requestedRole.Value, oData.Role))
                throw new ResultException(LoginRole.MismatchMessage(oData.Role), (int)HttpStatusCode.BadRequest);

            var oResult = new UserResponse()
            {
                Name = oData.Name,
                Role = oData.Role,
                UserId = oData.UserId,
                Token = oData.Token
            };
            return Ok(oResult);
        }
    }
}
