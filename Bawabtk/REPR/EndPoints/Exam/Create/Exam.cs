using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.ExamImplemention;
using Bawabtk.Security;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Exam.Create
{
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class Exam(BawabtkFactory<ExamOperationContract,ExamContract> bawabtkFactory):EndpointsAsync.WithRequest<ExamRequest>.WithActionResult<ExamResponse>
    {
        private readonly BawabtkFactory<ExamOperationContract, ExamContract> _bawabtkFactory = bawabtkFactory;
        [HttpPost(Route.ExamRoutes.Create)]
        public override async Task<ActionResult<ExamResponse>> HandleAsync(ExamRequest request, CancellationToken cancellationToken = default)
        {
            if (!await HttpContext.Guard().TeacherOwnsCourseAsync(request.CourseId)) return Forbid();
            var service = _bawabtkFactory.Build(nameof(Exam));
            var oData = new ExamOperationContract(request.CourseId, request.Title, request.MaxScore, request.PassingScore, request.LowGradeAlertThreshold, request.ExamDate, request.IsOnline, request.AttemptsAllowed);
        var oResult = await service.Create(oData);
            var response = new ExamResponse()
            {
                ExamId = oResult.ExamId,
                CourseId = oResult.CourseId,
                Title = oResult.Title,
                MaxScore = oResult.MaxScore,
                PassingScore = oResult.PassingScore,
                LowGradeAlertThreshold = oResult.LowGradeAlertThreshold,
                ExamDate = oResult.ExamDate,
                IsOnline = oResult.IsOnline,
                AttemptsAllowed = oResult.AttemptsAllowed
            };
            return Ok(response as dynamic);
        }
    }
    

    
}
