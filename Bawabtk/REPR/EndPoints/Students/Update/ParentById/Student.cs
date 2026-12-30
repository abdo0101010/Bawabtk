using CleanArchitecture.Core.Entites.Student;
using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.Student;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Endpoints.Attributes;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.Students.Update.ParentById
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class Student(BawabtkFactory<StudentOperationContract, StudentContract> bawabtkFactory) :EndpointsAsync.WithRequest<StudentRequest>.WithActionResult
    {
      private readonly  BawabtkFactory<StudentOperationContract, StudentContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.StudentRoutes.UpdateStudentParentId)]
        public override async Task<ActionResult> HandleAsync(StudentRequest request, CancellationToken cancellationToken = default)
        {

            // The id comes from the URL; the rest of the fields come from the JSON body.
            if (request.StudentId == Guid.Empty &&
                Guid.TryParse(HttpContext.Request.RouteValues["StudentId"]?.ToString(), out var routeId))
                request.StudentId = routeId;
            if (request.ParentId == Guid.Empty || request.StudentId == Guid.Empty)
                throw new ResultException("must send id for parent and student", ((int)HttpStatusCode.BadRequest));
            var service = _bawabtkFactory.Build(nameof(StudentProfile));
            await service.UpdateParentById(request.ParentId, request.StudentId);
            return Ok();
        }
    }
}
