using CleanArchitecture.Core.Entites.ExamResults;
using CleanArchitecture.Core.Entites.Exams;
using CleanArchitecture.Core.Entites.Student;
using CleanArchitecture.Core.Entites.StudentAnswers;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Services.ExamSubmission;
using huzcodes.Persistence.Interfaces.Repositories;

namespace CleanArchitecture.Service.Factories
{
    public class ExamSubmissionFactory<TRequest, TResponse>(
        IRepository<Exam> examRepo,
        IRepository<StudentProfile> studentRepo,
        IRepository<ExamResult> resultRepo,
        IRepository<StudentAnswer> answerRepo,
        IRepository<ExamAttempt> attemptRepo)
    {
        private readonly IRepository<Exam> _examRepo = examRepo;
        private readonly IRepository<StudentProfile> _studentRepo = studentRepo;
        private readonly IRepository<ExamResult> _resultRepo = resultRepo;
        private readonly IRepository<StudentAnswer> _answerRepo = answerRepo;
        private readonly IRepository<ExamAttempt> _attemptRepo = attemptRepo;

        public IExamSubmissionService<TRequest, TResponse> Build()
        {
            return new ExamSubmissionService<TRequest, TResponse>(
                _examRepo,
                _studentRepo,
                _resultRepo,
                _answerRepo,
                _attemptRepo);
        }
    }
}
