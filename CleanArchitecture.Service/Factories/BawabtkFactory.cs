using CleanArchitecture.Core.Entites.CourseLessons;
using CleanArchitecture.Core.Entites.CourseModules;
using CleanArchitecture.Core.Entites.Courses;
using CleanArchitecture.Core.Entites.ExamResults;
using CleanArchitecture.Core.Entites.Exams;
using CleanArchitecture.Core.Entites.ParentsProfile;
using CleanArchitecture.Core.Entites.Question;
using CleanArchitecture.Core.Entites.QuestionOption;
using CleanArchitecture.Core.Entites.Student;
using CleanArchitecture.Core.Entites.Users;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Services.Course;
using CleanArchitecture.Service.Services.CourseLesson;
using CleanArchitecture.Service.Services.CourseModule;
using CleanArchitecture.Service.Services.Exam;
using CleanArchitecture.Service.Services.ExamResult;
using CleanArchitecture.Service.Services.Parent;
using CleanArchitecture.Service.Services.Question;
using CleanArchitecture.Service.Services.QuestionOption;
using CleanArchitecture.Service.Services.Student;
using huzcodes.Persistence.Interfaces.Repositories;
namespace CleanArchitecture.Service.Factories
{
    public class BawabtkFactory<TRequest, TResponse>(IRepository<User> userrepository,IRepository<ParentProfile>parentrepository,IRepository<StudentProfile> stdrepository, IRepository<Course> Courserepo,IRepository<CourseModule> CourseModulerepo, IRepository<CourseLesson> CourseLessonrepo, IRepository<Exam> ExamRepository,IRepository<Question> QuestionRepository,IRepository<QuestionOption> QuestionOptionRepository,IRepository<ExamResult> ExamResultRepository,IRepository<CleanArchitecture.Core.Entites.Enrollment.Enrollment> enrollmentRepository,IRepository<CleanArchitecture.Core.Entites.AttendanceRecord.AttendanceRecord> attendanceRepository,IRepository<CleanArchitecture.Core.Entites.Progress.LessonProgress> lessonProgressRepository,IRepository<CleanArchitecture.Core.Entites.Exams.ExamAttempt> examAttemptRepository,IRepository<CleanArchitecture.Core.Entites.AutomatedNotificationLog> notificationLogRepository,IRepository<CleanArchitecture.Core.Entites.Users.RefreshToken> refreshTokenRepository,IRepository<CleanArchitecture.Core.Entites.Users.PasswordResetToken> passwordResetTokenRepository,
        IRepository<ExamResult> examResultForDeleteRepository)
    {
        private readonly IRepository<Course> _Courserepo = Courserepo;
        private readonly IRepository<CourseLesson> _CourseLessonrepo = CourseLessonrepo;
        private readonly IRepository<User> _userrepository = userrepository;
        private readonly IRepository<ParentProfile> _parentrepository = parentrepository;
        private readonly IRepository<StudentProfile> _stdrepository = stdrepository;
        private readonly IRepository<CourseModule> _CourseModulerepo = CourseModulerepo;
        private readonly IRepository<Exam> _ExamRepository = ExamRepository;
        private readonly IRepository<Question> _QuestionRepository = QuestionRepository;
        private readonly IRepository<QuestionOption> _QuestionOptionRepository = QuestionOptionRepository;
        private readonly IRepository<ExamResult> _ExamResultRepository = ExamResultRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.Enrollment.Enrollment> _enrollmentRepository = enrollmentRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.AttendanceRecord.AttendanceRecord> _attendanceRepository = attendanceRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.Progress.LessonProgress> _lessonProgressRepository = lessonProgressRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.Exams.ExamAttempt> _examAttemptRepository = examAttemptRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.AutomatedNotificationLog> _notificationLogRepository = notificationLogRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.Users.RefreshToken> _refreshTokenRepository = refreshTokenRepository;
        private readonly IRepository<CleanArchitecture.Core.Entites.Users.PasswordResetToken> _passwordResetTokenRepository = passwordResetTokenRepository;
        private readonly IRepository<ExamResult> _examResultForDeleteRepository = examResultForDeleteRepository;
        public IGenericServices<TRequest, TResponse> Build(string key)
        {
            switch (key)
            {
                case (nameof(StudentProfile)):
                    return new StudentService<TRequest, TResponse>(_userrepository, _stdrepository, _parentrepository,
                        _enrollmentRepository, _attendanceRepository, _lessonProgressRepository, _examAttemptRepository,
                        _notificationLogRepository, _refreshTokenRepository, _passwordResetTokenRepository, _examResultForDeleteRepository);
                case (nameof(ParentProfile)):
                    return new ParentService<TRequest, TResponse>(_userrepository, _stdrepository, _parentrepository);
                case (nameof(Course)):
                    return new CourseService<TRequest, TResponse>(_Courserepo, _userrepository);
                case (nameof(CourseModule)):
                    return new CourseModuleService<TRequest, TResponse>(_CourseModulerepo, _Courserepo);
                case (nameof(CourseLesson)):
                    return new CourseLessonService<TRequest, TResponse>(_CourseLessonrepo, _CourseModulerepo);
                case (nameof(Exam)): 
                    return new ExamService<TRequest, TResponse>(_ExamRepository, _Courserepo, _ExamResultRepository);
                case (nameof(Question)):
                    return new QuestionService<TRequest, TResponse>(_QuestionRepository, _ExamRepository);
                case (nameof(QuestionOption)):
                    return new QuestionOptionService<TRequest, TResponse>(_QuestionOptionRepository, _QuestionRepository);
                    case(nameof(ExamResult)):
                        return new ExamResultService<TRequest, TResponse>(_ExamResultRepository, _stdrepository, _userrepository, _ExamRepository);

                default:
                    throw new ArgumentException($"Invalid service key: {key}");
            }
        }

    }
}
