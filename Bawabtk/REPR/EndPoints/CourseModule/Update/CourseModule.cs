using Bawabtk.REPR.EndPoints.CourseModule.Create;
using CleanArchitecture.Service.Factories;
using Bawabtk.Security;
using CleanArchitecture.Shared.Contract.CourseModuleImplemention;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Endpoints.Attributes;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.CourseModule.Update
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class CourseModule(BawabtkFactory<CourseModuleOPerationContract, CourseModuleContract> bawabtkFactory) : EndpointsAsync.WithRequest<CourseModuleRequest>.WithActionResult<CourseModuleReaponse>
    {
        private readonly BawabtkFactory<CourseModuleOPerationContract, CourseModuleContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.CourseModuleRoutes.Update)]
        public override async Task<ActionResult<CourseModuleReaponse>> HandleAsync(CourseModuleRequest request, CancellationToken cancellationToken = default)
        {

            // The id comes from the URL; the rest of the fields come from the JSON body.
            if (request.CourseModuleId == Guid.Empty &&
                Guid.TryParse(HttpContext.Request.RouteValues["CourseModuleId"]?.ToString(), out var routeId))
                request.CourseModuleId = routeId;
            if (request.CourseModuleId == Guid.Empty)
                throw new ResultException("cannot send nullable request", ((int)HttpStatusCode.BadRequest));
            if (!await HttpContext.Guard().TeacherOwnsModuleAsync(request.CourseModuleId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(CleanArchitecture.Core.Entites.CourseModules.CourseModule));
            var Course = new CourseModuleOPerationContract()
            {
                CourseId=request.CourseId,
                SortOrder=request.SortOrder,
                Title=request.Title
            };
            var oData = await service.Update(Course, request.CourseModuleId);
            var oResult = new CourseModuleResponse()
            {
                _ModuleId=oData._ModuleId,
                CourseId=oData.CourseId,
                Title=oData.Title,
                SortOrder=oData.SortOrder
            };
            return Ok(oResult);
        }
    }
}
