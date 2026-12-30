using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.ExamImplemention;
using Bawabtk.Security;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Exam.Delete
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class Exam(BawabtkFactory<ExamOperationContract,ExamContract> bawabtkFactory): EndpointsAsync.WithRequest<ExamRequest>.WithActionResult
    {
        private readonly BawabtkFactory<ExamOperationContract, ExamContract> _bawabtkFactory = bawabtkFactory;
        [HttpDelete(Route.ExamRoutes.Delete)]
        public override async Task<ActionResult> HandleAsync(ExamRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
                return BadRequest("Request cannot be null.");
            if (!await HttpContext.Guard().TeacherOwnsExamAsync(request.ExamId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(Exam));
            await service.Delete(request.ExamId);
            
            return Ok();
        }
    }
    
    }

