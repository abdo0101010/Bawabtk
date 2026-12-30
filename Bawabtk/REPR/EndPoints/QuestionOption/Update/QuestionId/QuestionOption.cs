using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.QuestionOptionImplemention;
using Bawabtk.Security;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Endpoints.Attributes;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.QuestionOption.Update.QuestionId
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class QuestionOption(BawabtkFactory<QuestionOptionOperationContract, QuestionOptionContract> bawabtkFactory)
        : EndpointsAsync.WithRequest<QuestionOptionRequest>.WithActionResult
    {
        private readonly BawabtkFactory<QuestionOptionOperationContract, QuestionOptionContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.QuestionOptionRoutes.UpdateQuestionId)]
        public override async Task<ActionResult> HandleAsync(QuestionOptionRequest request, CancellationToken cancellationToken = default)
        {

            // The id comes from the URL; the rest of the fields come from the JSON body.
            if (request.OptionId == Guid.Empty &&
                Guid.TryParse(HttpContext.Request.RouteValues["OptionId"]?.ToString(), out var routeId))
                request.OptionId = routeId;
            if (request.OptionId == Guid.Empty || request.QuestionId == Guid.Empty)
                throw new ResultException("Cannot send null option id or null question id ", ((int)HttpStatusCode.BadRequest));
            if (!await HttpContext.Guard().TeacherOwnsOptionAsync(request.OptionId)) return Forbid();
            var Service = _bawabtkFactory.Build(nameof(CleanArchitecture.Core.Entites.QuestionOption.QuestionOption));
             await Service.UpdateParentById(request.QuestionId, request.OptionId);
            return Ok();

        }
    }
}
