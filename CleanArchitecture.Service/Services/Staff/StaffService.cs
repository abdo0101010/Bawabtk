using CleanArchitecture.Core.Entites.Staff;
using CleanArchitecture.Core.Entites.Staff.Specification;
using CleanArchitecture.Core.Entites.TeacherAssistants;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using System.Net;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;
using RefreshTokenEntity = CleanArchitecture.Core.Entites.Users.RefreshToken;

namespace CleanArchitecture.Service.Services.Staff
{
    /// <summary>
    /// The team screen's backend: add an assistant, grant or lower permissions, switch access
    /// off and on, and write one audit line for every one of those actions.
    /// </summary>
    public class StaffService(
        IRepository<UserEntity> userRepo,
        IRepository<TeacherAssistant> assistantLinkRepo,
        IRepository<StaffPermission> permissionRepo,
        IRepository<StaffAudit> auditRepo,
        IRepository<RefreshTokenEntity> refreshTokenRepo,
        IRepository<CleanArchitecture.Core.Entites.Courses.Course> courseRepo,
        IRepository<CleanArchitecture.Core.Entites.Enrollment.Enrollment> enrollmentRepo,
        IRepository<CleanArchitecture.Core.Entites.Payments.Payment> paymentRepo,
        IRepository<CleanArchitecture.Core.Entites.ExamResults.ExamResult> examResultRepo,
        ILogger<StaffService>? logger = null) : IStaffService
    {
        private readonly IRepository<UserEntity> _userRepo = userRepo;
        private readonly IRepository<TeacherAssistant> _assistantLinkRepo = assistantLinkRepo;
        private readonly IRepository<StaffPermission> _permissionRepo = permissionRepo;
        private readonly IRepository<StaffAudit> _auditRepo = auditRepo;
        private readonly IRepository<RefreshTokenEntity> _refreshTokenRepo = refreshTokenRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.Courses.Course> _courseRepo = courseRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.Enrollment.Enrollment> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.Payments.Payment> _paymentRepo = paymentRepo;
        private readonly IRepository<CleanArchitecture.Core.Entites.ExamResults.ExamResult> _examResultRepo = examResultRepo;
        private readonly ILogger<StaffService>? _logger = logger;

        public async Task<List<StaffMemberResult>> ListAsync(int teacherUserId)
        {
            var links = await _assistantLinkRepo.ListAsync(new ReadAssistantLinksByTeacherSpecification(teacherUserId));
            var permissions = await _permissionRepo.ListAsync(new ReadStaffPermissionsByTeacherSpecification(teacherUserId));

            return links
                .Where(l => l.AssistantUser != null)
                .Select(l => ToResult(l.AssistantUser!, permissions.Where(p => p.UserId == l.AssistantUserId)))
                .ToList();
        }

        public async Task<StaffMemberResult> CreateAsync(int teacherUserId, Guid actorUserId, CreateStaffCommand command)
        {
            if (string.IsNullOrWhiteSpace(command.FullName))
                throw new ResultException("اكتب اسم الموظف", (int)HttpStatusCode.BadRequest);

            if (string.IsNullOrWhiteSpace(command.Email) && string.IsNullOrWhiteSpace(command.PhoneNumber))
                throw new ResultException("لازم بريد إلكتروني أو رقم موبايل", (int)HttpStatusCode.BadRequest);

            if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
                throw new ResultException("كلمة السر لازم 8 حروف أو أرقام على الأقل", (int)HttpStatusCode.BadRequest);

            var email = (command.Email ?? string.Empty).Trim();
            var phone = (command.PhoneNumber ?? string.Empty).Trim();

            if (email.Length > 0)
            {
                var existing = await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByEmailSpecifition(email));
                if (existing != null)
                    throw new ResultException("البريد الإلكتروني ده مسجل قبل كده", (int)HttpStatusCode.BadRequest);
            }

            if (phone.Length > 0)
            {
                var existingPhone = await _userRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadByPhoneSpecification(phone));
                if (existingPhone != null)
                    throw new ResultException("رقم الموبايل ده مسجل قبل كده", (int)HttpStatusCode.BadRequest);
            }

            var user = new UserEntity(
                command.FullName.Trim(),
                phone,
                BCrypt.Net.BCrypt.HashPassword(command.Password),
                CleanArchitecture.Core.Entites.Enums.UserRole.Assistant,
                null,
                email.Length > 0 ? email : null,
                actorUserId);

            var savedUser = await _userRepo.AddAsync(user);

            var link = new TeacherAssistant(teacherUserId, savedUser.Id, actorUserId);
            await _assistantLinkRepo.AddAsync(link);

            // A new assistant starts with no permission rows at all, which means no access.
            await _auditRepo.AddAsync(new StaffAudit(
                teacherUserId, await ResolveActorIdAsync(actorUserId), savedUser.Id,
                StaffAuditAction.Created, "تمت الإضافة من غير أي صلاحيات", actorUserId));

            return ToResult(savedUser, Enumerable.Empty<StaffPermission>());
        }

        public async Task<StaffMemberResult> SetPermissionsAsync(int teacherUserId, Guid actorUserId, Guid staffUserId, List<StaffPermissionCommand> permissions)
        {
            var staff = await LoadStaffAsync(teacherUserId, staffUserId);
            var actorId = await ResolveActorIdAsync(actorUserId);

            var existing = await _permissionRepo.ListAsync(new ReadStaffPermissionsByTeacherSpecification(teacherUserId));
            var mine = existing.Where(p => p.UserId == staff.Id).ToList();

            var changes = new List<string>();

            foreach (var wanted in permissions ?? new List<StaffPermissionCommand>())
            {
                var row = mine.FirstOrDefault(p => p.Scope == wanted.Scope);

                if (row == null)
                {
                    if (wanted.Level == StaffLevel.None)
                        continue;

                    await _permissionRepo.AddAsync(new StaffPermission(teacherUserId, staff.Id, wanted.Scope, wanted.Level, actorUserId));
                    changes.Add($"{wanted.Scope}:{wanted.Level}");
                    continue;
                }

                if (row.Level == wanted.Level)
                    continue;

                row.SetLevel(wanted.Level, actorUserId);
                await _permissionRepo.UpdateAsync(row);
                changes.Add($"{wanted.Scope}:{wanted.Level}");
            }

            if (changes.Count > 0)
            {
                await _auditRepo.AddAsync(new StaffAudit(
                    teacherUserId, actorId, staff.Id, StaffAuditAction.PermissionsChanged,
                    string.Join(", ", changes), actorUserId));
            }

            var after = await _permissionRepo.ListAsync(new ReadStaffPermissionsByTeacherSpecification(teacherUserId));

            return ToResult(staff, after.Where(p => p.UserId == staff.Id));
        }

        public async Task<StaffMemberResult> SetActiveAsync(int teacherUserId, Guid actorUserId, Guid staffUserId, bool active)
        {
            var staff = await LoadStaffAsync(teacherUserId, staffUserId);
            var actorId = await ResolveActorIdAsync(actorUserId);

            // The owner can never be switched off, so the team screen cannot be locked out.
            if (staff.IsOwner)
                throw new ResultException("حساب صاحب المنصة مينفعش يتوقف", (int)HttpStatusCode.BadRequest);

            staff.IsActive = active;
            staff.ModifiedBy = actorUserId;
            staff.ModifiedOn = DateTimeOffset.Now;
            await _userRepo.UpdateAsync(staff);

            var link = await _assistantLinkRepo.FirstOrDefaultAsync(new ReadAssistantLinkSpecification(teacherUserId, staff.Id));
            if (link != null)
            {
                link.IsActive = active;
                link.ModifiedBy = actorUserId;
                link.ModifiedOn = DateTimeOffset.Now;
                await _assistantLinkRepo.UpdateAsync(link);
            }

            // Off means off right now: every live refresh token of that user is revoked, so the
            // session ends at the next refresh instead of lingering for hours.
            if (!active)
            {
                var tokens = await _refreshTokenRepo.ListAsync(
                    new CleanArchitecture.Core.Entites.Users.Specefication.ReadActiveRefreshTokensByUserIdSpecification(staff.Id));

                foreach (var token in tokens)
                {
                    token.RevokedAt = DateTimeOffset.Now;
                    await _refreshTokenRepo.UpdateAsync(token);
                }
            }

            await _auditRepo.AddAsync(new StaffAudit(
                teacherUserId, actorId, staff.Id,
                active ? StaffAuditAction.Activated : StaffAuditAction.Deactivated,
                active ? "activated" : "تم الإيقاف وإلغاء الجلسات",
                actorUserId));

            var permissions = await _permissionRepo.ListAsync(new ReadStaffPermissionsByTeacherSpecification(teacherUserId));

            return ToResult(staff, permissions.Where(p => p.UserId == staff.Id));
        }

        public async Task<List<StaffAuditResult>> ReadAuditAsync(int teacherUserId)
        {
            var rows = await _auditRepo.ListAsync(new ReadStaffAuditsByTeacherSpecification(teacherUserId));

            return await ToAuditResultsAsync(rows);
        }

        /// <summary>Turns audit rows into what the screen shows: who did it, to whom, and when.</summary>
        private async Task<List<StaffAuditResult>> ToAuditResultsAsync(IEnumerable<StaffAudit> rows)
        {
            var list = rows.ToList();
            var results = new List<StaffAuditResult>();

            foreach (var a in list)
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

        /// <summary>The full name, or the email when there is no name. Empty when the id is unknown.</summary>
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

        /// <summary>
        /// Removes a staff member. Only an assistant of this teacher, never the owner. If the
        /// assistant ever touched real data the row stays and is deactivated instead, because
        /// deleting it would orphan their history; either way the decision is written to the log.
        /// </summary>
        public async Task<StaffRemoveResult> RemoveAsync(int teacherUserId, Guid actorUserId, Guid staffUserId)
        {
            var staff = await LoadStaffAsync(teacherUserId, staffUserId);
            var actorId = await ResolveActorIdAsync(actorUserId);

            if (staff.IsOwner)
                throw new ResultException("حساب صاحب المنصة مينفعش يتشال", (int)HttpStatusCode.BadRequest);

            var hasRecords = await HasRecordsAsync(staff);

            if (hasRecords)
            {
                staff.IsActive = false;
                staff.ModifiedBy = actorUserId;
                staff.ModifiedOn = DateTimeOffset.Now;
                await _userRepo.UpdateAsync(staff);

                await _auditRepo.AddAsync(new StaffAudit(
                    teacherUserId, actorId, staff.Id, StaffAuditAction.Deactivated,
                    "اترفض الحذف لأن الحساب عليه بيانات، فاتوقف بدل الحذف", actorUserId));

                return new StaffRemoveResult
                {
                    Removed = false,
                    DeactivatedInstead = true,
                    Message = "الموظف ده عنده بيانات مرتبطة بيه (كورسات أو مدفوعات أو اشتراكات أو نتائج)، فاتوقف حسابه بدل ما يتمسح عشان السجل يفضل موجود"
                };
            }

            var link = await _assistantLinkRepo.FirstOrDefaultAsync(new ReadAssistantLinkSpecification(teacherUserId, staff.Id));
            if (link != null)
                await _assistantLinkRepo.DeleteAsync(link);

            var permissions = await _permissionRepo.ListAsync(new ReadStaffPermissionsByTeacherSpecification(teacherUserId));
            foreach (var permission in permissions.Where(p => p.UserId == staff.Id))
                await _permissionRepo.DeleteAsync(permission);

            var tokens = await _refreshTokenRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadActiveRefreshTokensByUserIdSpecification(staff.Id));
            foreach (var token in tokens)
                await _refreshTokenRepo.DeleteAsync(token);

            // Written before the user row goes, because the row carries the id the log points at.
            await _auditRepo.AddAsync(new StaffAudit(
                teacherUserId, actorId, staff.Id, StaffAuditAction.Removed,
                "تم الحذف: مفيش بيانات مرتبطة", actorUserId));

            await _userRepo.DeleteAsync(staff);

            return new StaffRemoveResult
            {
                Removed = true,
                DeactivatedInstead = false,
                Message = "تم حذف الموظف"
            };
        }

        private async Task<bool> HasRecordsAsync(UserEntity staff)
        {
            var byUser = staff._UserId;

            var courses = await _courseRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByTeacherIdSpecification(staff.Id));
            if (courses.Count > 0)
                return true;

            var enrollments = await _enrollmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadByStudentIdSpecification(staff.Id));
            if (enrollments.Count > 0)
                return true;

            var payments = await _paymentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Staff.Specification.ReadRowsCreatedByUserSpecification<CleanArchitecture.Core.Entites.Payments.Payment>(byUser));
            if (payments.Count > 0)
                return true;

            var results = await _examResultRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Staff.Specification.ReadRowsCreatedByUserSpecification<CleanArchitecture.Core.Entites.ExamResults.ExamResult>(byUser));
            if (results.Count > 0)
                return true;

            return false;
        }

        private async Task<UserEntity> LoadStaffAsync(int teacherUserId, Guid staffUserId)
        {
            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(staffUserId));

            if (user == null || user.Role != CleanArchitecture.Core.Entites.Enums.UserRole.Assistant)
                throw new ResultException("الموظف مش موجود", (int)HttpStatusCode.NotFound);

            var link = await _assistantLinkRepo.FirstOrDefaultAsync(new ReadAssistantLinkSpecification(teacherUserId, user.Id));
            if (link == null)
                throw new ResultException("الموظف ده مش تابع لحسابك", (int)HttpStatusCode.Forbidden);

            return user;
        }

        private async Task<int> ResolveActorIdAsync(Guid actorUserId)
        {
            if (actorUserId == Guid.Empty)
                return 0;

            var actor = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByIdSpecefication(actorUserId));

            return actor?.Id ?? 0;
        }

        private static StaffMemberResult ToResult(UserEntity user, IEnumerable<StaffPermission> permissions)
        {
            return new StaffMemberResult
            {
                UserId = user._UserId,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.ToString(),
                IsActive = user.IsActive,
                IsOwner = user.IsOwner,
                Permissions = permissions
                    .Where(p => p.Level != StaffLevel.None)
                    .Select(p => new StaffPermissionResult { Scope = p.Scope.ToString(), Level = p.Level.ToString() })
                    .ToList()
            };
        }
    }
}
