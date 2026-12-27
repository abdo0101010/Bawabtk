using CleanArchitecture.Core.Entites.ParentsProfile.Results;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Security;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using System.Net;
using static CleanArchitecture.Core.Entites.Enums;
using AttendanceEntity = CleanArchitecture.Core.Entites.AttendanceRecord.AttendanceRecord;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using ExamResultEntity = CleanArchitecture.Core.Entites.ExamResults.ExamResult;
using ParentProfileEntity = CleanArchitecture.Core.Entites.ParentsProfile.ParentProfile;
using RefreshTokenEntity = CleanArchitecture.Core.Entites.Users.RefreshToken;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Services.Parent
{
    /// <summary>
    /// The signed-in parent's own screen: his children with their attendance and grades, and the
    /// one account change he is allowed to make himself (his password).
    /// </summary>
    public class ParentPortalService(
        IRepository<ParentProfileEntity> parentRepo,
        IRepository<StudentProfileEntity> studentRepo,
        IRepository<AttendanceEntity> attendanceRepo,
        IRepository<ExamResultEntity> resultRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        IRepository<RefreshTokenEntity> refreshTokenRepo,
        IRepository<UserEntity> userRepo) : IParentPortalService
    {
        private readonly IRepository<ParentProfileEntity> _parentRepo = parentRepo;
        private readonly IRepository<StudentProfileEntity> _studentRepo = studentRepo;
        private readonly IRepository<AttendanceEntity> _attendanceRepo = attendanceRepo;
        private readonly IRepository<ExamResultEntity> _resultRepo = resultRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<RefreshTokenEntity> _refreshTokenRepo = refreshTokenRepo;
        private readonly IRepository<UserEntity> _userRepo = userRepo;

        private const int RecentGradesPerChild = 5;

        public async Task<ParentPortalOverview> ReadMyChildrenAsync(Guid parentProfileGuid, CancellationToken cancellationToken = default)
        {
            if (parentProfileGuid == Guid.Empty)
                throw new ResultException("الحساب مش معروف", (int)HttpStatusCode.Unauthorized);

            var parent = await _parentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.ParentsProfile.Specefication.ReadByIdSpecefication(parentProfileGuid));

            if (parent == null)
                throw new ResultException("حساب ولي الأمر مش موجود", (int)HttpStatusCode.NotFound);

            var children = await _studentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadAllByParentIdSpecification(parentProfileGuid));

            var overview = new ParentPortalOverview
            {
                ParentProfileGuid = parent._ParentProfileId,
                FullName = parent.User?.FullName ?? string.Empty,
                WhatsAppNumber = parent.WhatsAppNumber,
                PasswordIsPhoneNumber = UsesPhoneAsPassword(parent)
            };

            var studentIds = children.Select(c => c.Id).ToArray();

            var attendance = studentIds.Length == 0
                ? new List<AttendanceEntity>()
                : await _attendanceRepo.ListAsync(new CleanArchitecture.Core.Entites.AttendanceRecord.Specification.ReadByStudentIdsSpecification(studentIds));

            var results = studentIds.Length == 0
                ? new List<ExamResultEntity>()
                : await _resultRepo.ListAsync(new CleanArchitecture.Core.Entites.ExamResults.Specification.ReadByStudentIdsSpecification(studentIds));

            foreach (var child in children)
            {
                var records = attendance.Where(a => a.StudentId == child.Id).ToList();

                var summary = new ParentChildSummary
                {
                    StudentProfileGuid = child._StudentProfileId,
                    StudentUserGuid = child.User?._UserId ?? Guid.Empty,
                    FullName = child.User?.FullName ?? string.Empty,
                    GradeLevel = child.GradeLevel,
                    SchoolName = child.SchoolName,
                    ProfilePictureUrl = child.User?.ProfilePictureUrl,
                    UnifiedBarcode = child.UnifiedBarcode,
                    AttendancePresent = records.Count(a => a.Status == AttendanceStatus.Present),
                    AttendanceLate = records.Count(a => a.Status == AttendanceStatus.Late),
                    AttendanceAbsent = records.Count(a => a.Status == AttendanceStatus.Absent),
                    AttendanceTotal = records.Count
                };

                var attended = summary.AttendancePresent + summary.AttendanceLate;
                summary.AttendanceRate = summary.AttendanceTotal == 0
                    ? 0
                    : (int)Math.Round(attended * 100.0 / summary.AttendanceTotal);

                var enrollments = await _enrollmentRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveByStudentIdSpecification(child.Id));

                summary.Courses = enrollments
                    .Where(e => e.Course != null)
                    .Select(e => e.Course.Title)
                    .Distinct()
                    .ToList();

                summary.RecentGrades = results
                    .Where(r => r.StudentId == child.Id)
                    .OrderByDescending(r => r.SubmittedAt)
                    .Take(RecentGradesPerChild)
                    .Select(r => new ParentChildGrade
                    {
                        ExamTitle = r.Exam?.Title ?? string.Empty,
                        CourseTitle = r.Exam?.Course?.Title ?? string.Empty,
                        Score = r.Score,
                        MaxScore = r.Exam?.MaxScore ?? 0,
                        SubmittedAt = r.SubmittedAt
                    })
                    .ToList();

                overview.Children.Add(summary);
            }

            return overview;
        }

        public async Task ChangeMyPasswordAsync(Guid parentProfileGuid, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
        {
            if (parentProfileGuid == Guid.Empty)
                throw new ResultException("الحساب مش معروف", (int)HttpStatusCode.Unauthorized);

            var parent = await _parentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.ParentsProfile.Specefication.ReadByIdSpecefication(parentProfileGuid));

            if (parent?.User == null)
                throw new ResultException("حساب ولي الأمر مش موجود", (int)HttpStatusCode.NotFound);

            var user = parent.User;

            if (!VerifyPassword(currentPassword, user.PasswordHash))
                throw new ResultException("كلمة السر الحالية غلط", (int)HttpStatusCode.BadRequest);

            PasswordPolicy.Ensure(newPassword);

            if (newPassword.Trim() == currentPassword.Trim())
                throw new ResultException("كلمة السر الجديدة لازم تكون مختلفة عن القديمة", (int)HttpStatusCode.BadRequest);

            if (LooksLikePhoneNumber(newPassword, parent.WhatsAppNumber) || LooksLikePhoneNumber(newPassword, user.PhoneNumber))
                throw new ResultException("كلمة السر الجديدة لازم تكون غير رقم الموبايل", (int)HttpStatusCode.BadRequest);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.ModifiedOn = DateTimeOffset.Now;
            user.ModifiedBy = user._UserId;
            await _userRepo.UpdateAsync(user);

            // Other sessions keep running on a refresh token issued with the old password.
            var tokens = await _refreshTokenRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadActiveRefreshTokensByUserIdSpecification(user.Id));

            foreach (var token in tokens)
            {
                token.RevokedAt = DateTimeOffset.Now;
                token.ModifiedOn = DateTimeOffset.Now;
                token.ModifiedBy = user._UserId;
                await _refreshTokenRepo.UpdateAsync(token);
            }
        }

        private static bool UsesPhoneAsPassword(ParentProfileEntity parent)
        {
            if (parent.User == null || string.IsNullOrWhiteSpace(parent.User.PasswordHash))
                return false;

            // The old signup stored the WhatsApp number as the password. Anyone whose password still
            // matches it gets asked to change it - we never store the plain text, so this is the test.
            return VerifyPassword(parent.WhatsAppNumber, parent.User.PasswordHash);
        }

        private static bool VerifyPassword(string? password, string? hash)
        {
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hash))
                return false;

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hash);
            }
            catch
            {
                // A hash written by another scheme must not crash the dashboard.
                return false;
            }
        }

        private static bool LooksLikePhoneNumber(string password, string? phoneNumber)
        {
            var candidate = new string((password ?? string.Empty).Where(char.IsDigit).ToArray()).TrimStart('0');
            var phone = new string((phoneNumber ?? string.Empty).Where(char.IsDigit).ToArray()).TrimStart('0');

            return candidate.Length >= 7 && phone.Length >= 7 && candidate == phone;
        }
    }
}
