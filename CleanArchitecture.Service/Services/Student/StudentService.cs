using Azure.Core;
using BCrypt.Net;
using CleanArchitecture.Core.Entites.ParentsProfile;
using CleanArchitecture.Core.Entites.ParentsProfile.Specefication;
using CleanArchitecture.Core.Entites.Student;
using CleanArchitecture.Core.Entites.Users;
using CleanArchitecture.Core.Entites.Users.Specefication;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.Student;
using CleanArchitecture.Service.Security;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using System.Diagnostics.Contracts;
using System.Net;
using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Service.Services.Student
{
    public class StudentService<TRequest, TResponse>(IRepository<Core.Entites.Users.User> userrepo,IRepository<StudentProfile>stdrepo,IRepository<ParentProfile>parentrepo,
        IRepository<Core.Entites.Enrollment.Enrollment> enrollmentrepo,
        IRepository<Core.Entites.AttendanceRecord.AttendanceRecord> attendanceRepo,
        IRepository<Core.Entites.Progress.LessonProgress> progressRepo,
        IRepository<Core.Entites.Exams.ExamAttempt> attemptRepo,
        IRepository<Core.Entites.AutomatedNotificationLog> notificationRepo,
        IRepository<Core.Entites.Users.RefreshToken> refreshTokenRepo,
        IRepository<Core.Entites.Users.PasswordResetToken> resetTokenRepo,
        IRepository<Core.Entites.ExamResults.ExamResult> examResultRepo) : IGenericServices<TRequest, TResponse>
    {
        private readonly IRepository<Core.Entites.Users.User> _userrepo = userrepo;
        private readonly IRepository<StudentProfile> _stdrepo = stdrepo;
        private readonly IRepository<ParentProfile> _parentrepo = parentrepo;
        private readonly IRepository<Core.Entites.Enrollment.Enrollment> _enrollmentrepo = enrollmentrepo;
        private readonly IRepository<Core.Entites.AttendanceRecord.AttendanceRecord> _attendanceRepo = attendanceRepo;
        private readonly IRepository<Core.Entites.Progress.LessonProgress> _progressRepo = progressRepo;
        private readonly IRepository<Core.Entites.Exams.ExamAttempt> _attemptRepo = attemptRepo;
        private readonly IRepository<Core.Entites.AutomatedNotificationLog> _notificationRepo = notificationRepo;
        private readonly IRepository<Core.Entites.Users.RefreshToken> _refreshTokenRepo = refreshTokenRepo;
        private readonly IRepository<Core.Entites.Users.PasswordResetToken> _resetTokenRepo = resetTokenRepo;
        private readonly IRepository<Core.Entites.ExamResults.ExamResult> _examResultRepo = examResultRepo;

        public async ValueTask<TResponse> Create(TRequest request)
        {
            var oContract = request as StudentOperationContract;
            if (oContract == null)
                throw new ResultException("you must complete your information", (int)HttpStatusCode.BadRequest);

            if (oContract.StudentPhoneNumber == oContract.ParentWhatsAppNumber)
                throw new ResultException("Student phone number cannot be the same as Parent WhatsApp number", (int)HttpStatusCode.BadRequest);

            var specstd = new ReadByPhoneSpecification(oContract.StudentPhoneNumber);
            var stdnumcheck = await _userrepo.FirstOrDefaultAsync(specstd);
            if (stdnumcheck != null)
                throw new ResultException("The student phone number already exists", (int)HttpStatusCode.BadRequest);

            var specparent = new ReadByPhoneNumberSpecification(oContract.ParentWhatsAppNumber);
            var parentnumberexist = await _parentrepo.FirstOrDefaultAsync(specparent);

            if (!CleanArchitecture.Service.Platform.PlatformSettingsProvider.RegistrationsOpen)
                throw new ResultException("التسجيل مقفول حالياً. كلّم الدعم لو محتاج حساب.", (int)HttpStatusCode.BadRequest);

            PasswordPolicy.Ensure(oContract.Password);

            var NewUser = new Core.Entites.Users.User(
                oContract.StudentFullName,
                oContract.StudentPhoneNumber,
                BCrypt.Net.BCrypt.HashPassword(oContract.Password),
                UserRole.Student,
                oContract.ProfilePictureUrl,
                oContract.StudentEmail
            );
            var UStd = await _userrepo.AddAsync(NewUser);
            Guid parentProfileGuid;
            StudentProfile createdStudent;

            if (parentnumberexist == null)
            {
                // The parent's own password, chosen at signup. It used to be the WhatsApp number,
                // which anyone holding the phone number could type in.
                var parentPassword = EnsureParentPassword(oContract);

                var parentUser = new Core.Entites.Users.User(
                    fullName: oContract.ParentFullName,
                    phoneNumber: oContract.ParentWhatsAppNumber,
                    passwordHash: BCrypt.Net.BCrypt.HashPassword(parentPassword),
                    role: UserRole.Parent,
                    email: string.IsNullOrWhiteSpace(oContract.ParentEmail) ? null : oContract.ParentEmail.Trim()
                );
                await _userrepo.AddAsync(parentUser);

                var NewParent = new ParentProfile(
                    parentUser.Id,
                    parentUser._UserId,
                    oContract.ParentWhatsAppNumber,
                    oContract.RelationType,
                    oContract.ParentJobTitle,
                    oContract.Address
                );
                var parent = await _parentrepo.AddAsync(NewParent);

                parentProfileGuid = parent._ParentProfileId;
                var NewStd = new StudentProfile(UStd.Id, parent.Id, UStd._UserId, oContract.GradeLevel, oContract.SchoolName);
                createdStudent = await _stdrepo.AddAsync(NewStd);
            }
            else
            {
                parentProfileGuid = parentnumberexist._ParentProfileId;
                var NewStd = new StudentProfile(UStd.Id, parentnumberexist.Id, UStd._UserId, oContract.GradeLevel, oContract.SchoolName);
                createdStudent = await _stdrepo.AddAsync(NewStd); 
            }

            var studentResponse = new StudentContract()
            {
                StudentUserGuid = UStd._UserId,
                StudentProfileGuid = createdStudent._StudentProfileId,
                StudentName = UStd.FullName,
                ProfilePictureUrl = UStd.ProfilePictureUrl,
                ParentProfileGuid = parentProfileGuid,
                 UnifiedBarcode = createdStudent.UnifiedBarcode,
                GradeLevel = createdStudent.GradeLevel
            };

            if (studentResponse is TResponse response)
                return response;

            throw new ResultException("Invalid response type", (int)HttpStatusCode.InternalServerError);
        }
        /// <summary>
        /// Rules for the password the parent sets when his account is created: it exists, it passes
        /// the same policy as every other password, and it is neither his phone number nor the
        /// student's password (two accounts with one password means one leak opens both).
        /// </summary>
        private static string EnsureParentPassword(StudentOperationContract oContract)
        {
            var parentPassword = (oContract.ParentPassword ?? string.Empty).Trim();

            if (parentPassword.Length == 0)
                throw new ResultException("لازم تكتب كلمة سر لولي الأمر", (int)HttpStatusCode.BadRequest);

            PasswordPolicy.Ensure(parentPassword);

            var digits = new string(parentPassword.Where(char.IsDigit).ToArray());
            var phoneDigits = new string((oContract.ParentWhatsAppNumber ?? string.Empty).Where(char.IsDigit).ToArray()).TrimStart('0');
            var parentDigits = digits.TrimStart('0');

            if (digits.Length >= 7 && parentDigits.Length > 0 &&
                (parentDigits == phoneDigits || parentDigits.EndsWith(phoneDigits, StringComparison.Ordinal)))
                throw new ResultException("كلمة سر ولي الأمر لازم تكون غير رقم الموبايل", (int)HttpStatusCode.BadRequest);

            if (!string.IsNullOrEmpty(oContract.Password) && parentPassword == oContract.Password.Trim())
                throw new ResultException("كلمة سر ولي الأمر لازم تكون مختلفة عن كلمة سر الطالب", (int)HttpStatusCode.BadRequest);

            return parentPassword;
        }

        /// <summary>
        /// Deletes a student completely: his attendance, progress, exam attempts and results, enrollments
        /// and notifications first, then the profile, then his user row — and the parent row and parent
        /// user too when this was their last child. The old version deleted only the profile, which left
        /// a user row behind, so the public student count drifted away from the dashboard's.
        /// </summary>
        public async ValueTask Delete(Guid id)
        {
            var spec = new Core.Entites.Student.Specefication.ReadByIdSpecification(id);
            var oData = await _stdrepo.FirstOrDefaultAsync(spec);
            if (oData == null)
                throw new ResultException("cannot found this user", ((int)HttpStatusCode.NotFound));

            var studentDbId = oData.Id;
            var studentUserId = oData.UserId;
            var parentDbId = oData.ParentId;

            foreach (var row in await _attendanceRepo.ListAsync(new Core.Entites.Student.Specefication.StudentAttendanceSpecification(studentDbId)))
                await _attendanceRepo.DeleteAsync(row);
            foreach (var row in await _progressRepo.ListAsync(new Core.Entites.Student.Specefication.StudentLessonProgressSpecification(studentDbId)))
                await _progressRepo.DeleteAsync(row);
            foreach (var row in await _attemptRepo.ListAsync(new Core.Entites.Student.Specefication.StudentExamAttemptSpecification(studentDbId)))
                await _attemptRepo.DeleteAsync(row);
            foreach (var row in await _enrollmentrepo.ListAsync(new Core.Entites.Student.Specefication.StudentEnrollmentSpecification(studentDbId)))
                await _enrollmentrepo.DeleteAsync(row);
            foreach (var row in await _notificationRepo.ListAsync(new Core.Entites.Student.Specefication.StudentNotificationSpecification(studentDbId)))
                await _notificationRepo.DeleteAsync(row);
            foreach (var row in await _refreshTokenRepo.ListAsync(new Core.Entites.Student.Specefication.UserRefreshTokenSpecification(studentUserId)))
                await _refreshTokenRepo.DeleteAsync(row);
            foreach (var row in await _resetTokenRepo.ListAsync(new Core.Entites.Student.Specefication.UserPasswordResetTokenSpecification(studentUserId)))
                await _resetTokenRepo.DeleteAsync(row);

            foreach (var row in await _examResultRepo.ListAsync(new Core.Entites.Student.Specefication.StudentExamResultSpecification(studentDbId)))
                await _examResultRepo.DeleteAsync(row);

            await _stdrepo.DeleteAsync(oData);

            var studentUser = await _userrepo.FirstOrDefaultAsync(
                new Core.Entites.Student.Specefication.ReadUserByIntIdSpecification(studentUserId));
            if (studentUser != null)
                await _userrepo.DeleteAsync(studentUser);

            // The parent goes too when this was his last child in the platform.
            var siblings = await _stdrepo.ListAsync(
                new Core.Entites.Student.Specefication.StudentsByParentSpecification(parentDbId));
            if (siblings.Count == 0)
            {
                var parent = await _parentrepo.FirstOrDefaultAsync(
                    new Core.Entites.Student.Specefication.ReadParentByIntIdSpecification(parentDbId));
                if (parent != null)
                {
                    var parentUserId = parent.UserId;
                    await _parentrepo.DeleteAsync(parent);
                    var parentUser = await _userrepo.FirstOrDefaultAsync(
                        new Core.Entites.Student.Specefication.ReadUserByIntIdSpecification(parentUserId));
                    if (parentUser != null)
                        await _userrepo.DeleteAsync(parentUser);
                }
            }
        }

        public async ValueTask<List<TResponse>> Read()
        {
            var Spec = new Core.Entites.Student.Specefication.ReadSpecefication();
            var oData =await _stdrepo.ListAsync(Spec);
            if (oData == null || !oData.Any())
                return new List<TResponse>();
            var oResult = oData.Select(s => new StudentContract
            {
                StudentUserGuid = s.User != null ? s.User._UserId : Guid.Empty,
                StudentProfileGuid = s._StudentProfileId,
                ParentProfileGuid = s.Parent != null ? s.Parent._ParentProfileId : Guid.Empty,
                StudentName = s.User != null ? s.User.FullName : string.Empty,
                ProfilePictureUrl = s.User != null ? s.User.ProfilePictureUrl : null,
                UnifiedBarcode = s.UnifiedBarcode,
                GradeLevel = s.GradeLevel
            }).ToList();
            return oResult as dynamic;
        }

        public async ValueTask<TResponse> ReadById(Guid id)
        {
            var spec = new Core.Entites.Student.Specefication.ReadByIdSpecification(id);
            var oData =await _stdrepo.FirstOrDefaultAsync(spec);
            if (oData == null)
                throw new ResultException("cannot found this user", ((int)HttpStatusCode.NotFound));
            var oResult = new StudentContract()
            {
                GradeLevel = oData.GradeLevel,
                ParentProfileGuid = oData.Parent._ParentProfileId,
                StudentName = oData.User.FullName,
                ProfilePictureUrl = oData.User.ProfilePictureUrl,
                StudentProfileGuid = oData._StudentProfileId,
                StudentUserGuid = oData.User._UserId,
                UnifiedBarcode = oData.UnifiedBarcode,
                JoinedOn = oData.CreatedOn,
                ParentWhatsAppNumber = oData.Parent != null ? oData.Parent.WhatsAppNumber : null
            };
            return oResult as dynamic;
        }

        public async ValueTask<TResponse> ReadSingleByParentId(Guid id, Guid ParentId)
        {
            if (ParentId == Guid.Empty || id == Guid.Empty)
                throw new ResultException("cannot send null id", ((int)HttpStatusCode.BadRequest));
            var specparent = new Core.Entites.ParentsProfile.Specefication.ReadByIdSpecefication(ParentId);
            var parent = await _parentrepo.FirstOrDefaultAsync(specparent);
            if (parent == null)
                throw new ResultException("cannot found parent", ((int)HttpStatusCode.NotFound));
            var specstd = new Core.Entites.Student.Specefication.ReadByIdSpecification(id);
            var std = await _stdrepo.FirstOrDefaultAsync(specstd);
            var specresult = new Core.Entites.Student.Specefication.ReadSingleByParentId(ParentId, id);
            var oData = await _stdrepo.FirstOrDefaultAsync(specresult);
            if (oData == null)
                throw new ResultException("cannot found student for this parent", ((int)HttpStatusCode.NotFound));
            var oResult = new StudentContract()
            {
                GradeLevel=oData.GradeLevel,
                ParentProfileGuid=oData.Parent._ParentProfileId,
                StudentName=oData.User.FullName,
                ProfilePictureUrl=oData.User.ProfilePictureUrl,
                UnifiedBarcode=oData.UnifiedBarcode,
                StudentProfileGuid=oData._StudentProfileId,
                StudentUserGuid=oData.User._UserId,
                JoinedOn = oData.CreatedOn,
                ParentWhatsAppNumber = oData.Parent != null ? oData.Parent.WhatsAppNumber : null
            };
            return oResult as dynamic;
        }

        public async ValueTask<TResponse> Update(TRequest request, Guid id)
        {
            var oContract = request as StudentOperationContract;
            var spec = new Core.Entites.Student.Specefication.ReadByIdSpecification(id);
            var oData = await _stdrepo.FirstOrDefaultAsync(spec);
            if (oData == null)
                throw new ResultException("cannot found this user", ((int)HttpStatusCode.NotFound));
            // Only write the fields that were actually sent. The profile form sends a partial
            // body, and an empty phone number used to overwrite a required, unique column and
            // fail the whole save with "an error occurred while saving the entity changes".
            if (!string.IsNullOrWhiteSpace(oContract.GradeLevel))
                oData.GradeLevel = oContract.GradeLevel;
            if (!string.IsNullOrWhiteSpace(oContract.StudentFullName))
                oData.User.FullName = oContract.StudentFullName;
            if (oContract.SchoolName != null)
                oData.SchoolName = oContract.SchoolName;
            if (!string.IsNullOrWhiteSpace(oContract.ProfilePictureUrl))
                oData.User.ProfilePictureUrl = oContract.ProfilePictureUrl;

            // Only touch the password when one was actually sent: this used to re-hash an empty
            // string on every profile save, which silently locked the student out.
            if (!string.IsNullOrWhiteSpace(oContract.Password))
            {
                PasswordPolicy.Ensure(oContract.Password);
                oData.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(oContract.Password);
            }

            if (!string.IsNullOrWhiteSpace(oContract.StudentEmail) &&
                !string.Equals(oContract.StudentEmail.Trim(), oData.User.Email, StringComparison.OrdinalIgnoreCase))
            {
                var emailTaken = await _userrepo.FirstOrDefaultAsync(
                    new Core.Entites.Users.Specefication.ReadByEmailSpecifition(oContract.StudentEmail.Trim()));
                if (emailTaken != null && emailTaken.Id != oData.User.Id)
                    throw new ResultException("البريد الإلكتروني ده مستخدم بالفعل", (int)HttpStatusCode.BadRequest);
                oData.User.Email = oContract.StudentEmail.Trim();
            }

            if (!string.IsNullOrWhiteSpace(oContract.StudentPhoneNumber) &&
                oContract.StudentPhoneNumber != oData.User.PhoneNumber)
            {
                var phoneTaken = await _userrepo.FirstOrDefaultAsync(
                    new Core.Entites.Users.Specefication.ReadByPhoneSpecification(oContract.StudentPhoneNumber));
                if (phoneTaken != null && phoneTaken.Id != oData.User.Id)
                    throw new ResultException("رقم الموبايل ده مستخدم بالفعل", (int)HttpStatusCode.BadRequest);
                oData.User.PhoneNumber = oContract.StudentPhoneNumber;
            }

            if (!string.IsNullOrWhiteSpace(oContract.ParentWhatsAppNumber) &&
                oContract.ParentWhatsAppNumber != oData.Parent.WhatsAppNumber)
                oData.Parent.WhatsAppNumber = oContract.ParentWhatsAppNumber;
            
             
             await _stdrepo.UpdateAsync(oData);
            var oResult = new StudentContract()
            {
                GradeLevel = oData.GradeLevel,
                StudentName = oData.User.FullName,
                ProfilePictureUrl = oData.User.ProfilePictureUrl,
                ParentProfileGuid = oData.Parent._ParentProfileId,
                StudentProfileGuid = oData._StudentProfileId,
                StudentUserGuid = oData.User._UserId,
                UnifiedBarcode = oData.UnifiedBarcode

            };
            return oResult as dynamic;
        }

        public async ValueTask UpdateParentById(Guid ParentId,Guid contractid)
        {
            if (ParentId == Guid.Empty|| contractid == Guid.Empty)
                throw new ResultException("cannot send null id", ((int)HttpStatusCode.BadRequest));
            var specparent = new Core.Entites.ParentsProfile.Specefication.ReadByIdSpecefication(ParentId);
            var parent =await _parentrepo.FirstOrDefaultAsync(specparent);
            if(parent==null)
                throw new ResultException("cannot found parent", ((int)HttpStatusCode.NotFound));
            var specstd= new Core.Entites.Student.Specefication.ReadByIdSpecification(contractid);
            var std =await _stdrepo.FirstOrDefaultAsync(specstd);
            if (std == null)
                throw new ResultException("cannot found Student", ((int)HttpStatusCode.NotFound));
             std.SetParent(parent);
            await _stdrepo.UpdateAsync(std);
        }
    }
}
