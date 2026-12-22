using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.ExamSubmissionImplemention;
using Bawabtk.Security;
using huzcodes.Endpoints.Abstractions;
using huzcodes.Extensions.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Bawabtk.REPR.EndPoints.Exam.Submit
{
    [Authorize(Roles = "Student")]
    public class ExamSubmit(ExamSubmissionFactory<ExamSubmissionOperationContract, ExamSubmissionContract> factory)
        : EndpointsAsync.WithRequest<ExamSubmitRequest>.WithActionResult<ExamSubmitResponse>
    {
        private readonly ExamSubmissionFactory<ExamSubmissionOperationContract, ExamSubmissionContract> _factory = factory;

        [HttpPost(Route.ExamSubmissionRoutes.Submit)]
        public override async Task<ActionResult<ExamSubmitResponse>> HandleAsync(
            [FromBody] ExamSubmitRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
                throw new ResultException("invalid request data", (int)HttpStatusCode.BadRequest);

            if (!await HttpContext.Guard().StudentIsSelfAsync(request.StudentId)) return Forbid();
            var service = _factory.Build();

            var oContract = new ExamSubmissionOperationContract
            {
                ExamId = request.ExamId,
                StudentId = request.StudentId,
                Answers = (request.Answers ?? new List<ExamSubmitAnswerRequest>())
                    .Select(a => new ExamSubmissionAnswerOperationContract
                    {
                        QuestionId = a.QuestionId,
                        SelectedOptionId = a.SelectedOptionId
                    })
                    .ToList()
            };

            var oData = await service.SubmitAsync(oContract);

            var response = new ExamSubmitResponse
            {
                ExamAttemptId = oData.ExamAttemptId,
                ExamResultId = oData.ExamResultId,
                Score = oData.Score,
                MaxScore = oData.MaxScore,
                PassingScore = oData.PassingScore,
                Passed = oData.Passed,
                TotalQuestions = oData.TotalQuestions,
                CorrectAnswers = oData.CorrectAnswers,
                AttemptNumber = oData.AttemptNumber,
                AttemptsAllowed = oData.AttemptsAllowed,
                Answers = oData.Answers.Select(a => new ExamSubmitAnswerResponse
                {
                    QuestionId = a.QuestionId,
                    SelectedOptionId = a.SelectedOptionId,
                    IsCorrect = a.IsCorrect,
                    PointsAwarded = a.PointsAwarded
                }).ToList()
            };

            return Ok(response);
        }
    }
}
