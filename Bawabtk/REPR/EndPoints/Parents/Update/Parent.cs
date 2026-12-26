using CleanArchitecture.Core.Entites.ParentsProfile;
using CleanArchitecture.Service.Factories;
using Bawabtk.Security;
using CleanArchitecture.Shared.Contract.ParentImplemention;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Endpoints.Attributes;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.Parents.Update
{
    public class Parent(BawabtkFactory<ParentOperationContract, ParentContract> bawabtkFactory) : EndpointsAsync.WithRequest<ParentRequest>.WithActionResult<ParentResponse>
    {
        private readonly BawabtkFactory<ParentOperationContract, ParentContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.ParentRoutes.Update)]
        public override async Task<ActionResult<ParentResponse>> HandleAsync(ParentRequest request, CancellationToken cancellationToken = default)
        {

            // The id comes from the URL; the rest of the fields come from the JSON body.
            if (request.ParentId == Guid.Empty &&
                Guid.TryParse(HttpContext.Request.RouteValues["ParentId"]?.ToString(), out var routeId))
                request.ParentId = routeId;
            if (request.ParentId == Guid.Empty||request==null)
                throw new ResultException("cannot send nullable request", ((int)HttpStatusCode.BadRequest));
            if (!HttpContext.Guard().IsTeacher && !await HttpContext.Guard().ParentIsSelfAsync(request.ParentId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(ParentProfile));
            var oData = new ParentOperationContract()
            {
                Address = request.Address,
                FullName = request.FullName,
                WhatsAppNumber = request.WhatsAppNumber,
                Password = request.Password,
                ProfilePictureUrl = request.ProfilePictureUrl,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                JobTitle = request.JobTitle,
                ParentProfileId = request.ParentId

            };
            var oResult = await service.Update(oData, request.ParentId);
            var response = new ParentResponse()
            {
                Address = oResult.Address,
                FullName = oResult.FullName,
                JobTitle = oResult.JobTitle,
                WhatsAppNumber = oResult.WhatsAppNumber,
                ParentProfileGuid = oResult.ParentProfileGuid
            };
            return Ok(response as dynamic);
        }
    }
}
