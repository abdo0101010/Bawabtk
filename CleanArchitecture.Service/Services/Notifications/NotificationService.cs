using System.Net;
using CleanArchitecture.Core.Entites;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using static CleanArchitecture.Core.Entites.Enums;
using AttendanceRecordEntity = CleanArchitecture.Core.Entites.AttendanceRecord.AttendanceRecord;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using ExamResultEntity = CleanArchitecture.Core.Entites.ExamResults.ExamResult;
using LessonProgressEntity = CleanArchitecture.Core.Entites.Progress.LessonProgress;
using NotificationLogEntity = CleanArchitecture.Core.Entites.AutomatedNotificationLog;
using OfflineSessionEntity = CleanArchitecture.Core.Entites.OfflineSession.OfflineSession;
using ParentProfileEntity = CleanArchitecture.Core.Entites.ParentsProfile.ParentProfile;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Services.Notifications
{
    /// <summary>
    /// Builds the notification payloads worth having now (absence, exam result, monthly
    /// summary), writes one AutomatedNotificationLogs row per message, and hands each row to
    /// the dispatcher. The log is the record of what was sent and what failed.
    /// </summary>
    public class NotificationService(
        IRepository<NotificationLogEntity> logRepo,
        IRepository<OfflineSessionEntity> sessionRepo,
        IRepository<AttendanceRecordEntity> attendanceRepo,
        IRepository<ExamResultEntity> resultRepo,
        IRepository<StudentProfileEntity> studentRepo,
        IRepository<ParentProfileEntity> parentRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        IRepository<CourseEntity> courseRepo,
        IRepository<LessonProgressEntity> progressRepo,
        IRepository<UserEntity> userRepo,
        INotificationDispatcher dispatcher) : INotificationService
    {
        private readonly IRepository<NotificationLogEntity> _logRepo = logRepo;
        private readonly IRepository<OfflineSessionEntity> _sessionRepo = sessionRepo;
        private readonly IRepository<AttendanceRecordEntity> _attendanceRepo = attendanceRepo;
        private readonly IRepository<ExamResultEntity> _resultRepo = resultRepo;
        private readonly IRepository<StudentProfileEntity> _studentRepo = studentRepo;
        private readonly IRepository<ParentProfileEntity> _parentRepo = parentRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<LessonProgressEntity> _progressRepo = progressRepo;
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly INotificationDispatcher _dispatcher = dispatcher;

        public async Task<List<NotificationLogResult>> SendAbsenceAsync(Guid callerUserGuid, Guid sessionId)
        {
            var session = await ReadSessionAsync(sessionId);

            var records = await _attendanceRepo.ListAsync(
                new CleanArchitecture.Core.Entites.AttendanceRecord.Specification.ReadSessionAttendanceSpecification(session.Id));

            var absent = new List<(AttendanceRecordEntity Record, StudentContact Contact)>();

            foreach (var record in records.Where(r => r.Status == AttendanceStatus.Absent))
            {
                var contact = await LoadStudentAsync(record.StudentId);

                if (contact != null)
                    absent.Add((record, contact));
            }

            var results = new List<NotificationLogResult>();
            var sentAny = false;

            foreach (var item in absent)
            {
                var record = item.Record;
                var contact = item.Contact;
                var recipient = RecipientPhoneOf(contact);

                var log = new NotificationLogEntity(contact.Student.Id, recipient ?? string.Empty, NotificationType.AbsenceAlert, callerUserGuid, session.Id,
                    BuildAbsencePayload(session, contact));

                var result = await SaveLogAsync(log, "absence_alert", contact);
                results.Add(result);

                if (result.DeliveryStatus == DeliveryStatus.SentToN8n.ToString())
                {
                    sentAny = true;

                    // The attendance row remembers that the guardian already heard about it.
                    record.IsAbsenceAlertSent = true;
                    record.ModifiedOn = DateTimeOffset.Now;
                    record.ModifiedBy = callerUserGuid;
                    await _attendanceRepo.UpdateAsync(record);
                }
            }

            if (sentAny)
            {
                session.IsAbsenceWebhookTriggered = true;
                session.ModifiedOn = DateTimeOffset.Now;
                session.ModifiedBy = callerUserGuid;
                await _sessionRepo.UpdateAsync(session);
            }

            return results;
        }

        public async Task<NotificationLogResult> SendExamResultAsync(Guid callerUserGuid, Guid examResultId)
        {
            if (examResultId == Guid.Empty)
                throw new ResultException("exam result id is required", (int)HttpStatusCode.BadRequest);

            var result = await _resultRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.ExamResults.Specification.ReadByIdWithExamCourseAndStudentSpecification(examResultId));

            if (result == null)
                throw new ResultException("the exam result is not found", (int)HttpStatusCode.NotFound);

            var contact = await LoadStudentAsync(result.StudentId);

            if (contact == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            var recipient = RecipientPhoneOf(contact);
            var payload = BuildExamResultPayload(result, contact);

            var log = new NotificationLogEntity(contact.Student.Id, recipient ?? string.Empty, NotificationType.ExamResult, callerUserGuid, result.ExamId, payload);

            var saved = await SaveLogAsync(log, "exam_result", contact);

            if (saved.DeliveryStatus == DeliveryStatus.SentToN8n.ToString())
            {
                result.IsLowGradeAlertSent = true;
                result.ModifiedOn = DateTimeOffset.Now;
                result.ModifiedBy = callerUserGuid;
                await _resultRepo.UpdateAsync(result);
            }

            return saved;
        }

        public async Task<NotificationLogResult> SendMonthlySummaryAsync(Guid callerUserGuid, Guid studentGuid)
        {
            if (studentGuid == Guid.Empty)
                throw new ResultException("student id is required", (int)HttpStatusCode.BadRequest);

            var contact = await LoadStudentAsync(studentGuid);

            if (contact == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            var since = DateTimeOffset.Now.AddDays(-30);

            var attendance = await _attendanceRepo.ListAsync(
                new CleanArchitecture.Core.Entites.AttendanceRecord.Specification.ReadByStudentSinceSpecification(contact.Student.Id, since));

            var results = await _resultRepo.ListAsync(
                new CleanArchitecture.Core.Entites.ExamResults.Specification.ReadByStudentSinceSpecification(contact.Student.Id, since));

            var progress = await _progressRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Progress.Specification.ReadByStudentIdSpecification(contact.Student.Id));

            var payload = BuildMonthlySummaryPayload(contact, attendance, results, progress, since);
            var recipient = RecipientPhoneOf(contact);

            var log = new NotificationLogEntity(contact.Student.Id, recipient ?? string.Empty, NotificationType.MonthlyReport, callerUserGuid, null, payload);

            return await SaveLogAsync(log, "monthly_summary", contact);
        }

        public async Task<List<NotificationLogResult>> ReadLogsAsync(Guid callerUserGuid, Guid? studentGuid)
        {
            var teacher = await ReadUserAsync(callerUserGuid);

            var courses = await _courseRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadSpecification());

            var myCourseIds = courses.Where(c => c.TeacherId == teacher.Id).Select(c => c.Id).ToArray();

            if (myCourseIds.Length == 0)
                return new List<NotificationLogResult>();

            var studentIds = new List<int>();

            foreach (var courseId in myCourseIds)
            {
                var courseEnrollments = await _enrollmentRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveCourseWithStudentsSpecification(courseId));

                studentIds.AddRange(courseEnrollments.Select(e => e.StudentId));
            }

            var distinctStudentIds = studentIds.Distinct().ToList();

            if (studentGuid.HasValue && studentGuid.Value != Guid.Empty)
            {
                var student = await _studentRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Student.Specefication.ReadStudentRowByGuidSpecification(studentGuid.Value));

                if (student == null)
                    throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

                if (!distinctStudentIds.Contains(student.Id))
                    throw new ResultException("this student is not in one of your courses", (int)HttpStatusCode.Forbidden);

                distinctStudentIds = new List<int> { student.Id };
            }

            if (distinctStudentIds.Count == 0)
                return new List<NotificationLogResult>();

            var contacts = new Dictionary<int, StudentContact>();
            var logs = new List<NotificationLogEntity>();

            foreach (var studentId in distinctStudentIds)
            {
                var contact = await LoadStudentAsync(studentId);

                if (contact == null)
                    continue;

                contacts[studentId] = contact;

                var studentLogs = await _logRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.AutomatedNotificationLogSpecification.ReadByStudentIdSpecification(studentId));

                logs.AddRange(studentLogs);
            }

            return logs
                .OrderByDescending(l => l.CreatedOn)
                .Take(100)
                .Select(l => Map(l, contacts.TryGetValue(l.StudentId, out var contact) ? contact : null))
                .ToList();
        }

        private async Task<NotificationLogResult> SaveLogAsync(NotificationLogEntity log, string eventName, StudentContact contact)
        {
            var saved = await _logRepo.AddAsync(log);

            if (string.IsNullOrWhiteSpace(saved.RecipientPhone))
            {
                // No guardian phone on the account: the row is kept so the gap is visible.
                saved.DeliveryStatus = DeliveryStatus.Failed;
                saved.ErrorMessage = "there is no phone number for this student or his guardian";
                saved.ModifiedOn = DateTimeOffset.Now;
                await _logRepo.UpdateAsync(saved);

                return Map(saved, contact);
            }

            var dispatch = await _dispatcher.DispatchAsync(eventName, new
            {
                notificationLogId = saved._NotificationLogId.ToString(),
                studentId = contact.Student._StudentProfileId.ToString(),
                studentName = contact.User?.FullName ?? string.Empty,
                recipientPhone = saved.RecipientPhone,
                type = saved.NotificationType.ToString(),
                payload = saved.PayloadJson
            });

            if (dispatch.Sent)
            {
                saved.DeliveryStatus = DeliveryStatus.SentToN8n;
                saved.SentAt = DateTimeOffset.Now;
                saved.ErrorMessage = null;
            }
            else
            {
                saved.DeliveryStatus = DeliveryStatus.Failed;
                saved.ErrorMessage = Trim(dispatch.Error, 300);
            }

            saved.ModifiedOn = DateTimeOffset.Now;
            await _logRepo.UpdateAsync(saved);

            return Map(saved, contact);
        }

        private async Task<OfflineSessionEntity> ReadSessionAsync(Guid sessionId)
        {
            if (sessionId == Guid.Empty)
                throw new ResultException("session id is required", (int)HttpStatusCode.BadRequest);

            var session = await _sessionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.OfflineSession.Specefication.ReadByIdSpecification(sessionId));

            if (session == null)
                throw new ResultException("the session is not found", (int)HttpStatusCode.NotFound);

            return session;
        }

        private async Task<UserEntity> ReadUserAsync(Guid userGuid)
        {
            if (userGuid == Guid.Empty)
                throw new ResultException("the caller is not known", (int)HttpStatusCode.Unauthorized);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(userGuid));

            if (user == null)
                throw new ResultException("the account is not found", (int)HttpStatusCode.NotFound);

            return user;
        }

        /// <summary>
        /// The student, his guardian and his user row, loaded one row at a time on purpose:
        /// these three are needed together on every notification and the tables are small.
        /// </summary>
        private async Task<StudentContact?> LoadStudentAsync(int studentId)
        {
            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadStudentRowByIdSpecification(studentId));

            return student == null ? null : await BuildContactAsync(student);
        }

        private async Task<StudentContact?> LoadStudentAsync(Guid studentProfileGuid)
        {
            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadStudentRowByGuidSpecification(studentProfileGuid));

            return student == null ? null : await BuildContactAsync(student);
        }

        private async Task<StudentContact> BuildContactAsync(StudentProfileEntity student)
        {
            var parent = student.ParentId == 0
                ? null
                : await _parentRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.ParentsProfile.Specefication.ReadByIdSpecification(student.ParentId));

            var user = student.UserId == 0
                ? null
                : await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadUserRowByIdSpecification(student.UserId));

            return new StudentContact(student, parent, user);
        }

        private static string? RecipientPhoneOf(StudentContact contact)
        {
            var guardian = contact.Parent?.WhatsAppNumber;

            if (!string.IsNullOrWhiteSpace(guardian))
                return guardian.Trim();

            var own = contact.User?.PhoneNumber;

            return string.IsNullOrWhiteSpace(own) ? null : own.Trim();
        }

        private static string BuildAbsencePayload(OfflineSessionEntity session, StudentContact contact)
        {
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                kind = "absence",
                studentName = contact.User?.FullName,
                sessionTitle = session.Title,
                courseTitle = session.Course?.Title,
                centerName = session.CenterName,
                roomNumber = session.RoomNumber,
                startsAt = session.StartTime,
                endsAt = session.EndTime
            });
        }

        private static string BuildExamResultPayload(ExamResultEntity result, StudentContact contact)
        {
            var passingScore = result.Exam?.PassingScore ?? 0;
            var score = result.Score;

            return System.Text.Json.JsonSerializer.Serialize(new
            {
                kind = "exam_result",
                studentName = contact.User?.FullName,
                examTitle = result.Exam?.Title,
                courseTitle = result.Exam?.Course?.Title,
                score,
                maxScore = result.Exam?.MaxScore,
                passingScore,
                passed = score >= passingScore,
                lowGrade = score < passingScore,
                submittedAt = result.SubmittedAt,
                teacherFeedback = result.TeacherFeedback
            });
        }

        private static string BuildMonthlySummaryPayload(
            StudentContact contact,
            List<AttendanceRecordEntity> attendance,
            List<ExamResultEntity> results,
            List<LessonProgressEntity> progress,
            DateTimeOffset since)
        {
            var averageScore = results.Count == 0 ? 0 : Math.Round(results.Average(r => r.Score), 2);

            return System.Text.Json.JsonSerializer.Serialize(new
            {
                kind = "monthly_summary",
                studentName = contact.User?.FullName,
                from = since,
                to = DateTimeOffset.Now,
                attendance = new
                {
                    present = attendance.Count(a => a.Status == AttendanceStatus.Present),
                    late = attendance.Count(a => a.Status == AttendanceStatus.Late),
                    absent = attendance.Count(a => a.Status == AttendanceStatus.Absent)
                },
                exams = new
                {
                    count = results.Count,
                    averageScore
                },
                lessons = new
                {
                    completed = progress.Count(p => p.IsCompleted)
                }
            });
        }

        private static NotificationLogResult Map(NotificationLogEntity log, StudentContact? contact = null)
        {
            return new NotificationLogResult
            {
                NotificationLogId = log._NotificationLogId,
                StudentId = contact?.Student._StudentProfileId ?? Guid.Empty,
                StudentName = contact?.User?.FullName ?? string.Empty,
                RecipientPhone = log.RecipientPhone,
                Type = log.NotificationType.ToString(),
                DeliveryStatus = log.DeliveryStatus.ToString(),
                SentAt = log.SentAt,
                ErrorMessage = log.ErrorMessage,
                CreatedOn = log.CreatedOn
            };
        }

        private static string? Trim(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            return value.Length <= maxLength ? value : value[..maxLength];
        }

        private sealed record StudentContact(StudentProfileEntity Student, ParentProfileEntity? Parent, UserEntity? User);
    }
}
