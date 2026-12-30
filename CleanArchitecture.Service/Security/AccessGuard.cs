using CleanArchitecture.Core.Interfaces;
using huzcodes.Persistence.Interfaces.Repositories;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using CourseLessonEntity = CleanArchitecture.Core.Entites.CourseLessons.CourseLesson;
using CourseModuleEntity = CleanArchitecture.Core.Entites.CourseModules.CourseModule;
using ExamEntity = CleanArchitecture.Core.Entites.Exams.Exam;
using CenterEntity = CleanArchitecture.Core.Entites.Centers.Center;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using ExamResultEntity = CleanArchitecture.Core.Entites.ExamResults.ExamResult;
using OfflineSessionEntity = CleanArchitecture.Core.Entites.OfflineSession.OfflineSession;
using RoomEntity = CleanArchitecture.Core.Entites.Centers.Room;
using TeacherAssistantEntity = CleanArchitecture.Core.Entites.TeacherAssistants.TeacherAssistant;
using QuestionEntity = CleanArchitecture.Core.Entites.Question.Question;
using QuestionOptionEntity = CleanArchitecture.Core.Entites.QuestionOption.QuestionOption;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;
using ParentProfileEntity = CleanArchitecture.Core.Entites.ParentsProfile.ParentProfile;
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
        IRepository<ParentProfileEntity> parentRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        IRepository<CenterEntity> centerRepo,
        IRepository<RoomEntity> roomRepo,
        IRepository<OfflineSessionEntity> sessionRepo,
        IRepository<TeacherAssistantEntity> assistantLinkRepo,
        IRepository<CleanArchitecture.Core.Entites.Staff.StaffPermission> staffPermissionRepo,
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
        private readonly IRepository<ParentProfileEntity> _parentRepo = parentRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<CenterEntity> _centerRepo = centerRepo;
        private readonly IRepository<RoomEntity> _roomRepo = roomRepo;
        private readonly IRepository<OfflineSessionEntity> _sessionRepo = sessionRepo;
        private readonly IRepository<TeacherAssistantEntity> _assistantLinkRepo = assistantLinkRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.Staff.StaffPermission> _staffPermissionRepo = staffPermissionRepo;
        private readonly ICurrentUser _currentUser = currentUser;

        private int? _callerUserId;
        private bool _callerUserIdLoaded;

        public bool IsTeacher => _currentUser.Role == "Teacher" || _currentUser.Role == "Assistant";

        /// <summary>The platform admin: passes every role gate and every ownership check.</summary>
        public bool IsSuperAdmin => _currentUser.Role == "SuperAdmin";
        public bool IsStudent => _currentUser.Role == "Student";
        public bool IsParent => _currentUser.Role == "Parent";
        public Guid CallerId => _currentUser.Id;

        public bool IsSelfUser(Guid userId) => userId != Guid.Empty && userId == _currentUser.Id;

        /// <summary>
        /// Owner passes everywhere; a teacher passes inside their own account (the existing
        /// ownership guards still decide which courses are theirs); an assistant passes only
        /// when a permission row gives at least the asked level. No row means no access.
        /// </summary>
        public async Task<bool> CanAsync(Guid userId, CleanArchitecture.Core.Entites.Staff.StaffScope scope, CleanArchitecture.Core.Entites.Staff.StaffLevel level)
        {
            if (userId == Guid.Empty)
                return false;

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(userId));

            if (user == null || !user.IsActive)
                return false;

            if (user.IsOwner)
                return true;

            if (user.Role == CleanArchitecture.Core.Entites.Enums.UserRole.SuperAdmin)
                return true;

            if (user.Role == CleanArchitecture.Core.Entites.Enums.UserRole.Teacher)
                return true;

            if (user.Role != CleanArchitecture.Core.Entites.Enums.UserRole.Assistant)
                return false;

            var permissions = await _staffPermissionRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Staff.Specification.ReadStaffPermissionsByUserSpecification(user.Id));

            var granted = permissions
                .Where(p => p.Scope == scope)
                .Select(p => p.Level)
                .DefaultIfEmpty(CleanArchitecture.Core.Entites.Staff.StaffLevel.None)
                .Max();

            return (int)granted >= (int)level && granted != CleanArchitecture.Core.Entites.Staff.StaffLevel.None;
        }

        /// <summary>
        /// The photo endpoints are addressed by user id, but a student's token carries his
        /// student-profile id, so the student screens send that id instead. Accept either:
        /// a user id maps to itself, a student-profile id maps to the user behind it.
        /// </summary>
        public async Task<Guid> ResolveUserIdAsync(Guid id)
        {
            if (id == Guid.Empty)
                return Guid.Empty;

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(id));

            if (user != null)
                return user._UserId;

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(id));

            if (student != null)
                return student.User?._UserId ?? Guid.Empty;

            var parent = await _parentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.ParentsProfile.Specefication.ReadByIdSpecefication(id));

            return parent?.User?._UserId ?? Guid.Empty;
        }

        public async Task<bool> TeacherOwnsCourseAsync(Guid courseGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (courseGuid == Guid.Empty) return false;

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByIdSpecification(courseGuid));

            return course != null && course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsModuleAsync(Guid moduleGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (moduleGuid == Guid.Empty) return false;

            var module = await _moduleRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseModules.Specification.ReadByIdSpecification(moduleGuid));

            return module?.Course != null && module.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsLessonAsync(Guid lessonGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (lessonGuid == Guid.Empty) return false;

            var lesson = await _lessonRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.CourseLessons.Specification.ReadByIdWithCourseSpecification(lessonGuid));

            return lesson?.Module?.Course != null && lesson.Module.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsExamAsync(Guid examGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (examGuid == Guid.Empty) return false;

            var exam = await _examRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Exams.Specification.ReadByIdSpecification(examGuid));

            return exam?.Course != null && exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsQuestionAsync(Guid questionGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (questionGuid == Guid.Empty) return false;

            var question = await _questionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Question.Specification.ReadByIdWithExamCourseSpecification(questionGuid));

            return question?.Exam?.Course != null && question.Exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsOptionAsync(Guid optionGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (optionGuid == Guid.Empty) return false;

            var option = await _optionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.QuestionOptions.Specification.ReadByIdWithQuestionExamCourseSpecification(optionGuid));

            return option?.Question?.Exam?.Course != null && option.Question.Exam.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsResultAsync(Guid examResultGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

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

        public async Task<bool> TeacherOwnsCenterAsync(Guid centerGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (!IsTeacher || centerGuid == Guid.Empty) return false;

            var center = await _centerRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadCenterByIdSpecification(centerGuid));

            return center != null && center.CreatedBy == _currentUser.Id;
        }

        public async Task<bool> TeacherOwnsRoomAsync(Guid roomGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (!IsTeacher || roomGuid == Guid.Empty) return false;

            var room = await _roomRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadRoomByIdSpecification(roomGuid));

            return room?.Center != null && room.Center.CreatedBy == _currentUser.Id;
        }

        public async Task<bool> TeacherOwnsSessionAsync(Guid sessionGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (!IsTeacher || sessionGuid == Guid.Empty) return false;

            var session = await _sessionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.OfflineSession.Specefication.ReadByIdSpecification(sessionGuid));

            return session?.Course != null && session.Course.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherOwnsAssistantLinkAsync(Guid teacherAssistantGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (!IsTeacher || teacherAssistantGuid == Guid.Empty) return false;

            var link = await _assistantLinkRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.TeacherAssistants.Specification.ReadTeacherAssistantByIdSpecification(teacherAssistantGuid));

            return link != null && link.TeacherId == await CallerUserIdAsync();
        }

        public async Task<bool> TeacherTeachesStudentAsync(Guid studentProfileGuid)
        {
            // The platform admin is not limited to one teacher's data.
            if (IsSuperAdmin) return true;

            if (!IsTeacher || studentProfileGuid == Guid.Empty) return false;

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(studentProfileGuid));

            if (student == null) return false;

            var teacherUserId = await CallerUserIdAsync();

            var enrollments = await _enrollmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveByStudentIdSpecification(student.Id));

            return enrollments.Any(e => e.Course != null && e.Course.TeacherId == teacherUserId);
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

        public async Task<int> CallerUserIdAsync()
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
