using CleanArchitecture.Core.Entites.Student;
using CleanArchitecture.Service.Factories;
using Bawabtk.Security;
using CleanArchitecture.Shared.Contract.Student;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Endpoints.Attributes;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.Students.Update
{
    public class Student(BawabtkFactory<StudentOperationContract, StudentContract> bawabtkFactory) : EndpointsAsync.WithRequest<StudentRequest>.WithActionResult<StudentResponse>
    {
      private readonly  BawabtkFactory<StudentOperationContract, StudentContract> _bawabtkFactory = bawabtkFactory;
        [HttpPut(Route.StudentRoutes.Update)]
        public override async Task<ActionResult<StudentResponse>> HandleAsync(StudentRequest request, CancellationToken cancellationToken = default)
        {

            // The id comes from the URL; the rest of the fields come from the JSON body.
            if (request.StudentId == Guid.Empty &&
                Guid.TryParse(HttpContext.Request.RouteValues["StudentId"]?.ToString(), out var routeId))
                request.StudentId = routeId;
            if (request == null)
                throw new ResultException("cannot send null request ", ((int)HttpStatusCode.BadRequest));
            if (!HttpContext.Guard().IsTeacher && !await HttpContext.Guard().StudentIsSelfAsync(request.StudentId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(StudentProfile));
            var oData = new StudentOperationContract()
            {
                GradeLevel = request.GradeLevel,
                ParentWhatsAppNumber = request.ParentWhatsAppNumber,
                Password = request.Password,
                SchoolName = request.SchoolName,
                StudentFullName = request.StudentFullName,
                StudentPhoneNumber = request.StudentPhoneNumber,
                StudentEmail = request.StudentEmail
            };
            var oResult = await service.Update(oData, request.StudentId);
            var response = new StudentResponse()
            {

                GradeLevel = oResult.GradeLevel,
                StudentName = oResult.StudentName,
                ParentProfileGuid = oResult.ParentProfileGuid,
                StudentProfileGuid = oResult.StudentProfileGuid,
                StudentUserGuid = oResult.StudentUserGuid,
                UnifiedBarcode = oResult.UnifiedBarcode
            };
            return response as dynamic;
        }
    }
}
