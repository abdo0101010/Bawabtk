using CleanArchitecture.Core.Interfaces;
using huzcodes.Persistence.Interfaces.Repositories;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using CourseLessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using CourseModuleEntity = CleanArchitecture.Core.Entites.CourseModules.CourseModule;
using ExamEntity = CleanArchitecture.Core.Entites.Exams.Exam;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using ExamResultEntity = CleanArchitecture.Core.Entites.ExamResults.ExamResult;
using QuestionEntity = CleanArchitecture.Core.Entites.Question.Question;
using QuestionOptionEntity = CleanArchitecture.Core.Entites.QuestionOption.QuestionOption;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Security
{
    public class AccessGuard(
        IRepository<UserEntity> userRepo,
        IRepository<CourseEntity> courseRepo,
        IRepository<CourseModuleEntity> moduleRepo,
        IRepository<CourseLessonEntity> lessonRepo,
        IRepository<ExamEntity> examRepo,
        IRepository<QuestionEntity> questionRepo,
        IRepository<QuestionOptionEntity> optionRepo,
        IRepository<ExamResultEntity> resultRepo,
        IRepository<StudentProfileEntity> studentRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        ICurrentUser currentUser) : IAccessGuard
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<CourseModuleEntity> _moduleRepo = moduleRepo;
        private readonly IRepository<CourseLessonEntity> _lessonRepo = lessonRepo;
        private readonly IRepository<ExamEntity> _examRepo = examRepo;
        private readonly IRepository<QuestionEntity> _questionRepo = questionRepo;
        private readonly IRepository<QuestionOptionEntity> _optionRepo = optionRepo;
        private readonly IRepository<ExamResultEntity> _resultRepo = resultRepo;
        private readonly IRepository<StudentProfileEntity> _studentRepo = studentRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly ICurrentUser _currentUser = currentUser;

        private int? _callerUserId;
        private bool _callerUserIdLoaded;

        public bool IsTeacher => _currentUser.Role == "Teacher" || _currentUser.Role == "Assistant";
        public bool IsStudent => _currentUser.Role == "Student";
        public bool IsParent => _currentUser.Role == "Parent";
        public Guid CallerId => _currentUser.Id;

        public bool IsSelfUser(Guid userId) => userId != Guid.Empty && userId == _currentUser.Id;

        public async Task<bool> TeacherOwnsCourseAsync(Guid courseGuid)
        {
            if (courseGuid == Guid.Empty) return false;

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByIdSpecification(courseGuid));

            return course != null && course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsModuleAsync(Guid moduleGuid)
        {
            if (moduleGuid == Guid.Empty) return false;

            var module = await _moduleRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByIdSpecification(moduleGuid));

            return module?.Course != null && module.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsLessonAsync(Guid lessonGuid)
        {
            if (lessonGuid == Guid.Empty) return false;

            var lesson = await _lessonRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByIdWithCourseSpecification(lessonGuid));

            return lesson?.Module?.Course != null && lesson.Module.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsExamAsync(Guid examGuid)
        {
            if (examGuid == Guid.Empty) return false;

            var exam = await _examRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Exams.Specification.ReadByIdSpecification(examGuid));

            return exam?.Course != null && exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsQuestionAsync(Guid questionGuid)
        {
            if (questionGuid == Guid.Empty) return false;

            var question = await _questionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Question.Specification.ReadByIdWithExamCourseSpecification(questionGuid));

            return question?.Exam?.Course != null && question.Exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsOptionAsync(Guid optionGuid)
        {
            if (optionGuid == Guid.Empty) return false;

            var option = await _optionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.QuestionOptions.Specification.ReadByIdWithQuestionExamCourseSpecification(optionGuid));

            return option?.Question?.Exam?.Course != null && option.Question.Exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsResultAsync(Guid examResultGuid)
        {
            if (examResultGuid == Guid.Empty) return false;

            var result = await _resultRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.ExamResults.Specification.ReadByIdWithExamCourseAndStudentSpecification(examResultGuid));

            return result?.Exam?.Course != null && result.Exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public Task<bool> StudentIsSelfAsync(Guid studentProfileGuid)
        {
            return Task.FromResult(IsStudent && studentProfileGuid != Guid.Empty && studentProfileGuid == _currentUser.Id);
        }

        public async Task<bool> StudentOwnsResultAsync(Guid examResultGuid)
        {
            if (!IsStudent || examResultGuid == Guid.Empty) return false;

            var result = await _resultRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.ExamResults.Specification.ReadByIdWithExamCourseAndStudentSpecification(examResultGuid));

            return result?.Student != null && result.Student._StudentProfileId == _currentUser.Id;
        }

        public async Task<bool> StudentEnrolledInCourseAsync(Guid courseGuid)
        {
            if (!IsStudent || courseGuid == Guid.Empty) return false;

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByIdSpecification(courseGuid));

            if (course == null) return false;

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(_currentUser.Id));

            if (student == null) return false;

            var enrollment = await _enrollmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveByStudentAndCourseSpecification(student.Id, course.Id));

            return enrollment != null;
        }

        public async Task<bool> StudentEnrolledInLessonAsync(Guid lessonGuid)
        {
            if (!IsStudent || lessonGuid == Guid.Empty) return false;

            var lesson = await _lessonRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByIdWithCourseSpecification(lessonGuid));

            return lesson?.Module?.Course != null
                   && await StudentEnrolledInCourseAsync(lesson.Module.Course._CourseId);
        }

        public Task<bool> ParentIsSelfAsync(Guid parentProfileGuid)
        {
            return Task.FromResult(IsParent && parentProfileGuid != Guid.Empty && parentProfileGuid == _currentUser.Id);
        }

        public async Task<bool> ParentOwnsChildAsync(Guid studentProfileGuid)
        {
            if (!IsParent || studentProfileGuid == Guid.Empty) return false;

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(studentProfileGuid));

            return student?.Parent != null && student.Parent._ParentProfileId == _currentUser.Id;
        }

        private async Task<int> CallerUserIdAsync()
        {
            if (_callerUserIdLoaded)
                return _callerUserId ?? 0;

            _callerUserIdLoaded = true;

            if (_currentUser.Id == Guid.Empty)
                return 0;

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(_currentUser.Id));

            _callerUserId = user?.Id;

            return _callerUserId ?? 0;
        }
    }
}
