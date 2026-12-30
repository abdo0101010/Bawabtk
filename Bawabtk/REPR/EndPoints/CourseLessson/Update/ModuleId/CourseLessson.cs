using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.CourseLessonImplemention;
using Bawabtk.Security;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Endpoints.Attributes;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.CourseLessson.Update.ModuleId
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class CourseLessson(BawabtkFactory<CourseLessonOperationContract, CourseLessonContract> bawabtkFactory) : EndpointsAsync.WithRequest<CourseLesssonRequest>.WithActionResult<CourseLesssonResponse>
    {
        private readonly BawabtkFactory<CourseLessonOperationContract, CourseLessonContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.CourseLessoneRoutes.UpdateCourseModuleId)]
        public override async Task<ActionResult<CourseLesssonResponse>> HandleAsync(CourseLesssonRequest request, CancellationToken cancellationToken = default)
        {

            // The id comes from the URL; the rest of the fields come from the JSON body.
            if (request.CourseLessonId == Guid.Empty &&
                Guid.TryParse(HttpContext.Request.RouteValues["CourseLessonId"]?.ToString(), out var routeId))
                request.CourseLessonId = routeId;
            if (request.CourseModuleId == Guid.Empty || request.CourseLessonId == Guid.Empty)
                throw new ResultException("cannot send nullable request", ((int)HttpStatusCode.BadRequest));
            if (!await HttpContext.Guard().TeacherOwnsLessonAsync(request.CourseLessonId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(CleanArchitecture.Core.Entites.CourseLessons.CourseLesson));
            await service.UpdateParentById(request.CourseModuleId, request.CourseLessonId);
            return Ok();
        }
    }
}
