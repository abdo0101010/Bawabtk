using Bawabtk.REPR.EndPoints.CourseModule.Create;
using CleanArchitecture.Service.Factories;
using Bawabtk.Security;
using CleanArchitecture.Shared.Contract.CourseModuleImplemention;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.CourseModule.Update.CourseId
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class CourseModule(BawabtkFactory<CourseModuleOPerationContract, CourseModuleContract> bawabtkFactory) : EndpointsAsync.WithRequest<CourseModuleRequest>.WithActionResult
    {
        private readonly BawabtkFactory<CourseModuleOPerationContract, CourseModuleContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.CourseModuleRoutes.UpdateCourseId)]

        public override async Task<ActionResult> HandleAsync(CourseModuleRequest request, CancellationToken cancellationToken = default)
        {

            if (request.CourseModuleId == Guid.Empty || request.CourseId == Guid.Empty)
                throw new ResultException("cannot send nullable request", ((int)HttpStatusCode.BadRequest));
            if (!await HttpContext.Guard().TeacherOwnsModuleAsync(request.CourseModuleId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(CleanArchitecture.Core.Entites.CourseModules.CourseModule));
            await service.UpdateParentById(request.CourseId, request.CourseModuleId);
            return Ok();
        }
    }
}
