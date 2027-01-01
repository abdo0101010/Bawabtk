using CleanArchitecture.Core.Entites.Platform;
using CleanArchitecture.Core.Entites.Platform.Specification;
using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Entites.Staff;
using CleanArchitecture.Core.Entites.Staff.Specification;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Platform;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using System.Net;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using PaymentEntity = CleanArchitecture.Core.Entites.Payments.Payment;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;
using RefreshTokenEntity = CleanArchitecture.Core.Entites.Users.RefreshToken;
using TeacherAssistantEntity = CleanArchitecture.Core.Entites.TeacherAssistants.TeacherAssistant;

namespace CleanArchitecture.Service.Services.Admin
{
    /// <summary>
    /// The admin panel's backend: every teacher, every team, every payment, the platform
    /// settings and the whole change log. Read only where money is concerned - no refunds and
    /// no money movement from here.
    /// </summary>
    public class AdminService(
        IRepository<UserEntity> userRepo,
        IRepository<CourseEntity> courseRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        IRepository<PaymentEntity> paymentRepo,
        IRepository<TeacherAssistantEntity> assistantRepo,
        IRepository<StaffAudit> auditRepo,
        IRepository<PlatformSetting> settingRepo,
        IRepository<RefreshTokenEntity> refreshTokenRepo,
        IStaffService staffService,
        IPaymentService paymentService,
        CleanArchitecture.Service.Payments.PaymentSettings paymentSettings) : IAdminService
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<PaymentEntity> _paymentRepo = paymentRepo;
        private readonly IRepository<TeacherAssistantEntity> _assistantRepo = assistantRepo;
        private readonly IRepository<StaffAudit> _auditRepo = auditRepo;
        private readonly IRepository<PlatformSetting> _settingRepo = settingRepo;
        private readonly IRepository<RefreshTokenEntity> _refreshTokenRepo = refreshTokenRepo;
        private readonly IStaffService _staffService = staffService;
        private readonly IPaymentService _paymentService = paymentService;
        private readonly CleanArchitecture.Service.Payments.PaymentSettings _paymentSettings = paymentSettings;

        public async Task<List<AdminTeacherResult>> ListTeachersAsync()
        {
            var teachers = await _userRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByRoleSpecification(
                    CleanArchitecture.Core.Entites.Enums.UserRole.Teacher));

            var results = new List<AdminTeacherResult>();

            foreach (var teacher in teachers)
            {
                var courses = await _courseRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Courses.Specification.ReadByTeacherIdSpecification(teacher.Id));

                var courseIds = courses.Select(c => c.Id).ToList();
                var enrollments = courseIds.Count == 0
                    ? new List<EnrollmentEntity>()
                    : await _enrollmentRepo.ListAsync(
                        new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadByCourseIdsSpecification(courseIds));

                var staff = await _assistantRepo.ListAsync(
                    new ReadAssistantLinksByTeacherSpecification(teacher.Id));

                var log = await _paymentService.ReadTeacherLogAsync(teacher.Id);
                var revenue = log.Payments.Where(p => string.Equals(p.Status, "paid", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Amount);

                results.Add(new AdminTeacherResult
                {
                    UserId = teacher._UserId,
                    FullName = teacher.FullName,
                    Email = teacher.Email,
                    PhoneNumber = teacher.PhoneNumber,
                    IsActive = teacher.IsActive,
                    IsOwner = teacher.IsOwner,
                    PhotoUrl = teacher.ProfilePictureUrl,
                    Courses = courses.Count,
                    Students = enrollments.Select(e => e.StudentId).Distinct().Count(),
                    Staff = staff.Count,
                    Revenue = revenue
                });
            }

            return results;
        }

        public async Task<AdminTeacherResult> SetTeacherActiveAsync(Guid actorUserId, Guid teacherUserId, bool active)
        {
            var teacher = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(teacherUserId));

            if (teacher == null || (teacher.Role != CleanArchitecture.Core.Entites.Enums.UserRole.Teacher
                                    && teacher.Role != CleanArchitecture.Core.Entites.Enums.UserRole.SuperAdmin))
                throw new ResultException("المعلم مش موجود", (int)HttpStatusCode.NotFound);

            if (teacher.IsOwner || teacher.Role == CleanArchitecture.Core.Entites.Enums.UserRole.SuperAdmin)
                throw new ResultException("حساب الأدمن مينفعش يتوقف", (int)HttpStatusCode.BadRequest);

            teacher.IsActive = active;
            teacher.ModifiedBy = actorUserId;
            teacher.ModifiedOn = DateTimeOffset.Now;
            await _userRepo.UpdateAsync(teacher);

            if (!active)
            {
                var tokens = await _refreshTokenRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadActiveRefreshTokensByUserIdSpecification(teacher.Id));

                foreach (var token in tokens)
                {
                    token.RevokedAt = DateTimeOffset.Now;
                    await _refreshTokenRepo.UpdateAsync(token);
                }
            }

            await WriteAuditAsync(teacher.Id, actorUserId, teacher.Id,
                active ? StaffAuditAction.Activated : StaffAuditAction.Deactivated,
                active ? "تم تشغيل حساب المعلم" : "تم إيقاف حساب المعلم وإلغاء الجلسات");

            var list = await ListTeachersAsync();
            return list.First(t => t.UserId == teacher._UserId);
        }

        public async Task<List<StaffMemberResult>> ListStaffAsync(int teacherUserId)
            => await _staffService.ListAsync(teacherUserId);

        public async Task<StaffMemberResult> SetStaffActiveAsync(Guid actorUserId, int teacherUserId, Guid staffUserId, bool active)
            => await _staffService.SetActiveAsync(teacherUserId, actorUserId, staffUserId, active);

        public async Task<StaffMemberResult> SetStaffPermissionsAsync(Guid actorUserId, int teacherUserId, Guid staffUserId, List<StaffPermissionCommand> permissions)
            => await _staffService.SetPermissionsAsync(teacherUserId, actorUserId, staffUserId, permissions);

        public async Task<List<StaffAuditResult>> ReadAuditAsync(int? teacherUserId)
        {
            if (teacherUserId.HasValue)
                return await _staffService.ReadAuditAsync(teacherUserId.Value);

            var rows = await _auditRepo.ListAsync(new ReadAllStaffAuditsSpecification());
            return await BuildAuditResultsAsync(rows);
        }

        public Task<PlatformSettingsResult> ReadSettingsAsync()
        {
            return Task.FromResult(new PlatformSettingsResult
            {
                SubscriptionDurationMonths = PlatformSettingsProvider.SubscriptionDurationMonths,
                RefundPolicyText = PlatformSettingsProvider.RefundPolicyText,
                SupportEmail = PlatformSettingsProvider.SupportEmail,
                RegistrationsOpen = PlatformSettingsProvider.RegistrationsOpen,
                PaymentMode = string.Equals(_paymentSettings.Fawaterak?.BaseUrl ?? string.Empty, "https://staging.fawaterk.com", StringComparison.OrdinalIgnoreCase)
                    ? "test"
                    : "live"
            });
        }

        public async Task<PlatformSettingsResult> SaveSettingsAsync(Guid actorUserId, PlatformSettingsResult settings)
        {
            if (settings.SubscriptionDurationMonths <= 0 || settings.SubscriptionDurationMonths > 60)
                throw new ResultException("مدة الاشتراك لازم تكون بين شهر و60 شهر", (int)HttpStatusCode.BadRequest);

            if (string.IsNullOrWhiteSpace(settings.SupportEmail) || !settings.SupportEmail.Contains('@'))
                throw new ResultException("اكتب بريد دعم صحيح", (int)HttpStatusCode.BadRequest);

            await SaveSettingAsync("subscriptionDurationMonths", settings.SubscriptionDurationMonths.ToString(), actorUserId);
            await SaveSettingAsync("refundPolicyText", settings.RefundPolicyText ?? string.Empty, actorUserId);
            await SaveSettingAsync("supportEmail", settings.SupportEmail, actorUserId);
            await SaveSettingAsync("registrationsOpen", settings.RegistrationsOpen ? "true" : "false", actorUserId);

            PlatformSettingsProvider.Load(
                settings.SubscriptionDurationMonths,
                settings.RefundPolicyText,
                settings.SupportEmail,
                settings.RegistrationsOpen);

            await WriteAuditAsync(0, actorUserId, 0, StaffAuditAction.SettingsChanged,
                $"تم تعديل إعدادات المنصة: المدة {settings.SubscriptionDurationMonths} شهر، التسجيل {(settings.RegistrationsOpen ? "مفتوح" : "مقفول")}");

            return await ReadSettingsAsync();
        }

        public async Task<List<TeacherPaymentRow>> ListPaymentsAsync(Guid? teacherUserId, string? status, DateTimeOffset? from, DateTimeOffset? to)
        {
            var rows = new List<TeacherPaymentRow>();

            if (teacherUserId.HasValue && teacherUserId.Value != Guid.Empty)
            {
                var one = await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(teacherUserId.Value));

                if (one != null)
                {
                    var single = await _paymentService.ReadTeacherLogAsync(one.Id);
                    rows.AddRange(single.Payments);
                }
            }
            else
            {
                var teachers = await _userRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByRoleSpecification(
                        CleanArchitecture.Core.Entites.Enums.UserRole.Teacher));

                foreach (var teacher in teachers)
                {
                    var log = await _paymentService.ReadTeacherLogAsync(teacher.Id);
                    rows.AddRange(log.Payments);
                }
            }

            var query = rows.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(p => string.Equals(p.Status, status, StringComparison.OrdinalIgnoreCase));

            if (from.HasValue)
                query = query.Where(p => p.CreatedOn >= from.Value);

            if (to.HasValue)
                query = query.Where(p => p.CreatedOn <= to.Value);

            return query.OrderByDescending(p => p.CreatedOn).ToList();
        }

        private async Task SaveSettingAsync(string key, string value, Guid actorUserId)
        {
            var row = await _settingRepo.FirstOrDefaultAsync(new ReadPlatformSettingSpecification(key));

            if (row == null)
            {
                row = new PlatformSetting { Key = key, Value = value, CreatedBy = actorUserId, CreatedOn = DateTimeOffset.Now, ModifiedBy = actorUserId, ModifiedOn = DateTimeOffset.Now };
                await _settingRepo.AddAsync(row);
                return;
            }

            row.Value = value;
            row.ModifiedBy = actorUserId;
            row.ModifiedOn = DateTimeOffset.Now;
            await _settingRepo.UpdateAsync(row);
        }

        private async Task WriteAuditAsync(int teacherId, Guid actorUserId, int targetUserId, StaffAuditAction action, string detail)
        {
            var actor = actorUserId == Guid.Empty
                ? null
                : await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(actorUserId));

            await _auditRepo.AddAsync(new StaffAudit(
                teacherId, actor?.Id ?? 0, targetUserId, action, detail, actorUserId));
        }

        private async Task<List<StaffAuditResult>> BuildAuditResultsAsync(IEnumerable<StaffAudit> rows)
        {
            var results = new List<StaffAuditResult>();

            foreach (var a in rows)
            {
                results.Add(new StaffAuditResult
                {
                    CreatedOn = a.CreatedOn,
                    Action = a.Action.ToString(),
                    Detail = a.Detail,
                    ActorUserId = a.ActorUserId,
                    TargetUserId = a.TargetUserId,
                    ActorName = await NameOfAsync(a.ActorUserId),
                    TargetName = await NameOfAsync(a.TargetUserId)
                });
            }

            return results;
        }

        private async Task<string> NameOfAsync(int userId)
        {
            if (userId <= 0)
                return string.Empty;

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadUserRowByIdSpecification(userId));

            if (user == null)
                return string.Empty;

            return string.IsNullOrWhiteSpace(user.FullName) ? (user.Email ?? string.Empty) : user.FullName;
        }
    }
}
