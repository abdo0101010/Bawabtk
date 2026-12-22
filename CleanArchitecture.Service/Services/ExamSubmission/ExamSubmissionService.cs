using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.ExamSubmissionImplemention;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using System.Net;
using static CleanArchitecture.Core.Entites.Enums;
using ExamEntity = CleanArchitecture.Core.Entites.Exams.Exam;
using ExamAttemptEntity = CleanArchitecture.Core.Entites.Exams.ExamAttempt;
using ExamResultEntity = CleanArchitecture.Core.Entites.ExamResults.ExamResult;
using QuestionEntity = CleanArchitecture.Core.Entites.Question.Question;
using StudentAnswerEntity = CleanArchitecture.Core.Entites.StudentAnswers.StudentAnswer;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;

namespace CleanArchitecture.Service.Services.ExamSubmission
{
    public class ExamSubmissionService<TRequest, TResponse>(
        IRepository<ExamEntity> examRepo,
        IRepository<StudentProfileEntity> studentRepo,
        IRepository<ExamResultEntity> resultRepo,
        IRepository<StudentAnswerEntity> answerRepo,
        IRepository<ExamAttemptEntity> attemptRepo) : IExamSubmissionService<TRequest, TResponse>
    {
        private readonly IRepository<ExamEntity> _examRepo = examRepo;
        private readonly IRepository<StudentProfileEntity> _studentRepo = studentRepo;
        private readonly IRepository<ExamResultEntity> _resultRepo = resultRepo;
        private readonly IRepository<StudentAnswerEntity> _answerRepo = answerRepo;
        private readonly IRepository<ExamAttemptEntity> _attemptRepo = attemptRepo;

        public async ValueTask<TResponse> SubmitAsync(TRequest request)
        {
            var oContract = request as ExamSubmissionOperationContract;
            if (oContract == null)
                throw new ResultException("cannot send null request", (int)HttpStatusCode.BadRequest);

            if (oContract.ExamId == Guid.Empty || oContract.StudentId == Guid.Empty)
                throw new ResultException("exam id and student id are required", (int)HttpStatusCode.BadRequest);

            var exam = await _examRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Exams.Specification.ReadByIdWithQuestionsSpecification(oContract.ExamId));

            if (exam == null)
                throw new ResultException("the exam is not found", (int)HttpStatusCode.NotFound);

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(oContract.StudentId));

            if (student == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            if (exam.Questions == null || exam.Questions.Count == 0)
                throw new ResultException("this exam has no questions yet", (int)HttpStatusCode.BadRequest);

            var previousAttempts = await _resultRepo.ListAsync(
                new CleanArchitecture.Core.Entites.ExamResults.Specification.ReadByExamAndStudentSpecification(exam.Id, student.Id));

            var attemptNumber = previousAttempts.Count + 1;
            if (exam.AttemptsAllowed > 0 && attemptNumber > exam.AttemptsAllowed)
                throw new ResultException($"this student already used the {exam.AttemptsAllowed} attempt(s) allowed for this exam", (int)HttpStatusCode.BadRequest);

            var submitted = ReadSubmittedAnswers(exam, oContract);

            decimal total = 0;
            var correctAnswers = 0;
            var graded = new List<GradedAnswer>();

            foreach (var question in exam.Questions.OrderBy(q => q.SortOrder).ThenBy(q => q.Id))
            {
                submitted.TryGetValue(question.Id, out var selectedOptionId);

                var isCorrect = selectedOptionId.HasValue
                                && question.Options.Any(o => o.Id == selectedOptionId.Value && o.IsCorrect);

                var points = isCorrect ? question.Points : 0;

                total += points;
                if (isCorrect) correctAnswers++;

                graded.Add(new GradedAnswer(question, selectedOptionId, isCorrect, points));
            }

            var createdBy = student.User?._UserId ?? Guid.Empty;

            var attempt = new ExamAttemptEntity(exam.Id, student.Id, createdBy)
            {
                SubmittedAt = DateTimeOffset.Now,
                Status = AttemptStatus.Graded,
                Score = total
            };
            var savedAttempt = await _attemptRepo.AddAsync(attempt);

            // Every attempt gets its own result row, and the answers hang off that result.
            var examResult = new ExamResultEntity(total, createdBy);
            examResult.SetExam(exam);
            examResult.SetStudent(student);

            // GET /ExamResult reads GradedByUser, so the exam teacher is recorded as the grader
            // of an automatically graded result.
            if (exam.Course?.Teacher != null)
                examResult.SetUser(exam.Course.Teacher);
            var savedResult = await _resultRepo.AddAsync(examResult);

            foreach (var answer in graded)
            {
                var row = new StudentAnswerEntity(
                    savedResult.Id,
                    answer.Question.Id,
                    answer.SelectedOptionId,
                    answer.IsCorrect,
                    answer.PointsAwarded,
                    createdBy);

                await _answerRepo.AddAsync(row);
            }

            var oResult = new ExamSubmissionContract
            {
                ExamAttemptId = savedAttempt._ExamAttemptId,
                ExamResultId = savedResult._ExamResultId,
                Score = total,
                MaxScore = exam.MaxScore,
                PassingScore = exam.PassingScore,
                Passed = total >= exam.PassingScore,
                TotalQuestions = exam.Questions.Count,
                CorrectAnswers = correctAnswers,
                AttemptNumber = attemptNumber,
                AttemptsAllowed = exam.AttemptsAllowed,
                Answers = graded.Select(a => new ExamSubmissionAnswerContract
                {
                    QuestionId = a.Question._QuestionId,
                    SelectedOptionId = a.SelectedOptionId.HasValue
                        ? a.Question.Options.First(o => o.Id == a.SelectedOptionId.Value)._OptionId
                        : null,
                    IsCorrect = a.IsCorrect,
                    PointsAwarded = a.PointsAwarded
                }).ToList()
            };

            return oResult as dynamic;
        }

        private static Dictionary<int, int?> ReadSubmittedAnswers(ExamEntity exam, ExamSubmissionOperationContract oContract)
        {
            var submitted = new Dictionary<int, int?>();

            foreach (var answer in oContract.Answers ?? new List<ExamSubmissionAnswerOperationContract>())
            {
                var question = exam.Questions.FirstOrDefault(q => q._QuestionId == answer.QuestionId);
                if (question == null)
                    throw new ResultException($"question {answer.QuestionId} is not part of this exam", (int)HttpStatusCode.BadRequest);

                if (!answer.SelectedOptionId.HasValue)
                {
                    submitted[question.Id] = null;
                    continue;
                }

                var option = question.Options.FirstOrDefault(o => o._OptionId == answer.SelectedOptionId.Value);
                if (option == null)
                    throw new ResultException($"option {answer.SelectedOptionId} does not belong to question {answer.QuestionId}", (int)HttpStatusCode.BadRequest);

                submitted[question.Id] = option.Id;
            }

            return submitted;
        }

        private sealed record GradedAnswer(
            QuestionEntity Question,
            int? SelectedOptionId,
            bool IsCorrect,
            decimal PointsAwarded);
    }
}
