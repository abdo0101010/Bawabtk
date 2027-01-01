using System.Net;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Service.Payments;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using static CleanArchitecture.Core.Entites.Enums;
using CourseEntity = CleanArchitecture.Core.Entites.Courses.Course;
using EnrollmentEntity = CleanArchitecture.Core.Entites.Enrollment.Enrollment;
using PaymentEntity = CleanArchitecture.Core.Entites.Payments.Payment;
using PeriodEntity = CleanArchitecture.Core.Entites.Subscriptions.SubscriptionPeriod;
using StudentProfileEntity = CleanArchitecture.Core.Entites.Student.StudentProfile;

namespace CleanArchitecture.Service.Services.Payment
{
    /// <summary>
    /// The money flow: a pending row and a checkout link, then one idempotent webhook that
    /// turns the row into a paid subscription. The gateway itself sits behind IPaymentProvider.
    /// </summary>
    public class PaymentService(
        IRepository<StudentProfileEntity> studentRepo,
        IRepository<CourseEntity> courseRepo,
        IRepository<EnrollmentEntity> enrollmentRepo,
        IRepository<PaymentEntity> paymentRepo,
        IRepository<PeriodEntity> periodRepo,
        IPaymentProvider paymentProvider,
        PaymentSettings settings,
        ILogger<PaymentService>? logger = null) : IPaymentService
    {
        private readonly IRepository<StudentProfileEntity> _studentRepo = studentRepo;
        private readonly IRepository<CourseEntity> _courseRepo = courseRepo;
        private readonly IRepository<EnrollmentEntity> _enrollmentRepo = enrollmentRepo;
        private readonly IRepository<PaymentEntity> _paymentRepo = paymentRepo;
        private readonly IRepository<PeriodEntity> _periodRepo = periodRepo;
        private readonly IPaymentProvider _paymentProvider = paymentProvider;
        private readonly PaymentSettings _settings = settings;
        private readonly ILogger<PaymentService>? _logger = logger;

        public async Task<PaymentCheckoutResult> CheckoutAsync(Guid studentProfileGuid, Guid courseGuid)
        {
            if (studentProfileGuid == Guid.Empty)
                throw new ResultException("student id is required", (int)HttpStatusCode.BadRequest);

            if (courseGuid == Guid.Empty)
                throw new ResultException("course id is required", (int)HttpStatusCode.BadRequest);

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(studentProfileGuid));

            if (student == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            var course = await _courseRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByIdSpecification(courseGuid));

            if (course == null)
                throw new ResultException("the course is not found", (int)HttpStatusCode.NotFound);

            if (!course.IsPublished)
                throw new ResultException("this course is not published yet", (int)HttpStatusCode.BadRequest);

            var alreadyActive = await _enrollmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveByStudentAndCourseSpecification(student.Id, course.Id));

            if (alreadyActive != null)
                throw new ResultException("this student is already subscribed to this course", (int)HttpStatusCode.BadRequest);

            var subscriptionType = MapSubscriptionType(course.CourseType);
            var createdBy = student.User?._UserId ?? studentProfileGuid;
            var amount = course.Price;
            var currency = string.IsNullOrWhiteSpace(_settings.Currency) ? "EGP" : _settings.Currency;

            // A free course needs no gateway.
            if (amount <= 0)
            {
                var freeEnrollment = new EnrollmentEntity(student.Id, course.Id, subscriptionType, 0, createdBy, EndsAt(DateTimeOffset.Now))
                {
                    Status = EnrollmentStatus.Active
                };
                var saved = await _enrollmentRepo.AddAsync(freeEnrollment);
                await AddPeriodAsync(saved.Id, subscriptionType, 0, DateTimeOffset.Now, createdBy);

                return new PaymentCheckoutResult
                {
                    PaymentId = Guid.Empty,
                    PaymentUrl = null,
                    Amount = 0,
                    Currency = currency,
                    AlreadyActive = true,
                    Status = "active"
                };
            }

            // Reuse the enrollment row of an unpaid earlier attempt instead of piling up rows.
            var enrollment = await _enrollmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadPendingByStudentAndCourseSpecification(student.Id, course.Id));

            if (enrollment == null)
            {
                var newEnrollment = new EnrollmentEntity(student.Id, course.Id, subscriptionType, 0, createdBy, null)
                {
                    Status = EnrollmentStatus.Pending
                };
                enrollment = await _enrollmentRepo.AddAsync(newEnrollment);
            }

            // Reuse the invoice that is still pending for this enrollment instead of creating a new one.
            var reuseSince = DateTimeOffset.Now.AddHours(-48);
            var pendingPayment = await _paymentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Payments.Specification.ReadPendingPaymentByEnrollmentSpecification(enrollment.Id, reuseSince));

            if (pendingPayment != null && !string.IsNullOrWhiteSpace(pendingPayment.PaymentUrl))
            {
                return new PaymentCheckoutResult
                {
                    PaymentId = pendingPayment._PaymentId,
                    PaymentUrl = pendingPayment.PaymentUrl,
                    Amount = pendingPayment.Amount,
                    Currency = pendingPayment.Currency,
                    AlreadyActive = false,
                    Status = "pending"
                };
            }

            var payment = new PaymentEntity(enrollment.Id, amount, PaymentMethod.Card, createdBy, currency)
            {
                Provider = _paymentProvider.Name
            };
            payment = await _paymentRepo.AddAsync(payment);

            var (firstName, lastName) = SplitName(student.User?.FullName);

            try
            {
                var link = await _paymentProvider.CreatePaymentLinkAsync(new PaymentLinkRequest
                {
                    PaymentId = payment._PaymentId,
                    CourseId = course._CourseId,
                    StudentId = student._StudentProfileId,
                    ItemName = course.Title,
                    Amount = amount,
                    Currency = currency,
                    CustomerFirstName = firstName,
                    CustomerLastName = lastName,
                    CustomerEmail = student.User?.Email,
                    CustomerPhone = student.User?.PhoneNumber
                });

                payment.ProviderReference = Trim(link.ProviderReference, 100);
                payment.PaymentUrl = Trim(link.Url, 300);
                payment.ModifiedOn = DateTimeOffset.Now;
                await _paymentRepo.UpdateAsync(payment);

                return new PaymentCheckoutResult
                {
                    PaymentId = payment._PaymentId,
                    PaymentUrl = link.Url,
                    Amount = amount,
                    Currency = currency,
                    AlreadyActive = false,
                    Status = "pending"
                };
            }
            catch (Exception ex)
            {
                payment.Status = PaymentStatus.Failed;
                    payment.PaymentUrl = null;
                payment.FailureReason = Trim(ex.Message, 300);
                payment.ModifiedOn = DateTimeOffset.Now;
                await _paymentRepo.UpdateAsync(payment);

                throw new ResultException($"could not create the payment link: {ex.Message}", (int)HttpStatusCode.BadGateway);
            }
        }

        public async Task<bool> HandlePaidWebhookAsync(string rawBody)
        {
            if (string.IsNullOrWhiteSpace(rawBody))
                return false;

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(rawBody);
            }
            catch (JsonException)
            {
                return false;
            }

            using (document)
            {
                var root = document.RootElement;
                var status = GetString(root, "status");

                // The customer picked an async method (Fawry, Aman, ...): the paid webhook comes later.
                if (string.Equals(status, "pending", StringComparison.OrdinalIgnoreCase))
                    return true;

                var transactionId = GetString(root, "transaction_id") ?? GetString(root, "transactionId");
                var transactionKey = GetString(root, "transaction_key") ?? GetString(root, "transactionKey");
                var paymentMethod = GetString(root, "payment_method") ?? GetString(root, "paymentMethod");
                var signature = GetString(root, "transactionHashKey") ?? GetString(root, "hashKey");

                if (!IsSignatureValid(transactionId, transactionKey, paymentMethod, signature))
                    return false;

                var payment = await FindPaymentAsync(GetString(root, "pay_load"), transactionKey);
                if (payment == null)
                    return false;

                // Fawaterak retries; a paid row means the work is already done.
                if (payment.Status == PaymentStatus.Paid)
                    return true;

                var paidAmount = GetDecimal(root, "paidAmount") ?? GetDecimal(root, "amount");
                if (paidAmount.HasValue && paidAmount.Value != payment.Amount)
                {
                    payment.Status = PaymentStatus.Failed;
                    payment.PaymentUrl = null;
                    payment.FailureReason = Trim($"the paid amount {paidAmount.Value} does not match the invoice {payment.Amount}", 300);
                    payment.ModifiedOn = DateTimeOffset.Now;
                    await _paymentRepo.UpdateAsync(payment);

                    // Accepted so the gateway stops retrying; the row records why it was not activated.
                    return true;
                }

                payment.Status = PaymentStatus.Paid;
                payment.PaymentUrl = null;
                payment.PaidAt = DateTimeOffset.Now;
                payment.Method = MapMethod(paymentMethod) ?? payment.Method;
                if (!string.IsNullOrWhiteSpace(transactionKey))
                    payment.ProviderReference = Trim(transactionKey, 100);
                payment.ModifiedOn = DateTimeOffset.Now;
                await _paymentRepo.UpdateAsync(payment);

                await ActivateEnrollmentAsync(payment);

                return true;
            }
        }

        /// <summary>
        /// The gateway is the only authority on a payment, so ask it. A webhook can be missed or
        /// refused (a cancelled 3-D Secure attempt sends none at all), and the student is left
        /// looking at "still confirming" for money that never left. This settles the row.
        /// </summary>
        public async Task<PaymentReconcileResult> ReconcileAsync(Guid callerProfileGuid, Guid paymentGuid)
        {
            if (paymentGuid == Guid.Empty)
                throw new ResultException("الدفعة مش معروفة", (int)HttpStatusCode.BadRequest);

            var payment = await _paymentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Payments.Specification.ReadPaymentByIdSpecification(paymentGuid));

            if (payment == null)
                throw new ResultException("الدفعة مش موجودة", (int)HttpStatusCode.NotFound);

            var enrollment = await _enrollmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadEnrollmentByIdSpecification(payment.EnrollmentId));

            if (enrollment == null)
                throw new ResultException("الاشتراك مش موجود", (int)HttpStatusCode.NotFound);

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadStudentRowByIdSpecification(enrollment.StudentId));

            // Only the student the payment belongs to may ask about it.
            if (student == null || student._StudentProfileId != callerProfileGuid)
                throw new ResultException("الدفعة دي مش بتاعتك", (int)HttpStatusCode.Forbidden);

            var current = Describe(payment);

            // Nothing left to settle, and a paid row is never re-opened.
            if (payment.Status != PaymentStatus.Pending)
                return current;

            var gateway = await _paymentProvider.GetTransactionStatusAsync(payment.ProviderReference ?? string.Empty);

            if (gateway == null)
                return current;

            if (gateway.Paid)
            {
                payment.Status = PaymentStatus.Paid;
                payment.PaymentUrl = null;
                payment.PaidAt = DateTimeOffset.Now;
                payment.ModifiedOn = DateTimeOffset.Now;
                await _paymentRepo.UpdateAsync(payment);

                await ActivateEnrollmentAsync(payment);

                return Describe(payment);
            }

            var text = (gateway.StatusText ?? string.Empty).Trim().ToLowerInvariant();

            // "unpaid" alone is not a verdict - an async method can still be on its way. Only a
            // cancelled or declined transaction closes the row.
            var failed = text.Contains("fail") || text.Contains("cancel") || text.Contains("declin") || text.Contains("reject");

            if (failed)
            {
                payment.Status = PaymentStatus.Failed;
                payment.PaymentUrl = null;
                payment.FailureReason = Trim($"the gateway reports the payment as {gateway.StatusText}", 300);
                payment.ModifiedOn = DateTimeOffset.Now;
                await _paymentRepo.UpdateAsync(payment);
            }

            return Describe(payment);
        }

        private static PaymentReconcileResult Describe(PaymentEntity payment) => new()
        {
            PaymentId = payment._PaymentId,
            Status = payment.Status switch
            {
                PaymentStatus.Paid => "paid",
                PaymentStatus.Failed => "failed",
                _ => "pending"
            },
            FailureReason = payment.FailureReason
        };

        public async Task<bool> HandleFailedWebhookAsync(string rawBody)
        {
            if (string.IsNullOrWhiteSpace(rawBody))
                return false;

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(rawBody);
            }
            catch (JsonException)
            {
                return false;
            }

            using (document)
            {
                var root = document.RootElement;
                var transactionId = GetString(root, "transaction_id") ?? GetString(root, "transactionId");
                var transactionKey = GetString(root, "transaction_key") ?? GetString(root, "transactionKey");
                var paymentMethod = GetString(root, "payment_method") ?? GetString(root, "paymentMethod");
                var signature = GetString(root, "hashKey") ?? GetString(root, "transactionHashKey");

                if (!IsSignatureValid(transactionId, transactionKey, paymentMethod, signature))
                    return false;

                var payment = await FindPaymentAsync(GetString(root, "pay_load"), transactionKey);
                if (payment == null)
                    return false;

                // A failure notice never undoes a payment that already went through.
                if (payment.Status == PaymentStatus.Paid)
                    return true;

                payment.Status = PaymentStatus.Failed;
                    payment.PaymentUrl = null;
                payment.FailureReason = Trim(GetString(root, "errorMessage") ?? "the payment failed at the gateway", 300);
                payment.ModifiedOn = DateTimeOffset.Now;
                await _paymentRepo.UpdateAsync(payment);

                return true;
            }
        }

        public async Task<List<StudentSubscriptionResult>> ReadMySubscriptionsAsync(Guid studentProfileGuid)
        {
            if (studentProfileGuid == Guid.Empty)
                throw new ResultException("student id is required", (int)HttpStatusCode.BadRequest);

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(studentProfileGuid));

            if (student == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            var enrollments = await _enrollmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadActiveByStudentIdSpecification(student.Id));

            var now = DateTimeOffset.Now;

            return enrollments.Select(enrollment =>
            {
                var period = enrollment.SubscriptionPeriods?
                    .OrderByDescending(p => p.StartsAt)
                    .FirstOrDefault();

                return new StudentSubscriptionResult
                {
                    CourseId = enrollment.Course?._CourseId ?? Guid.Empty,
                    CourseTitle = enrollment.Course?.Title ?? string.Empty,
                    Status = enrollment.Status.ToString(),
                    StartsAt = period?.StartsAt ?? enrollment.EnrolledAt,
                    EndsAt = period?.EndsAt ?? enrollment.ExpiresAt,
                    AmountPaid = enrollment.AmountPaid,
                    IsActive = enrollment.Status == EnrollmentStatus.Active
                               && (enrollment.ExpiresAt == null || enrollment.ExpiresAt > now)
                };
            }).ToList();
        }


        public async Task<TeacherPaymentLog> ReadTeacherLogAsync(int teacherUserId)
        {
            var policy = ReadPolicy();
            var log = new TeacherPaymentLog
            {
                ProviderConfigured = policy.ProviderConfigured,
                Provider = policy.Provider,
                Mode = policy.Mode
            };

            if (teacherUserId <= 0)
                return log;

            var courses = await _courseRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Courses.Specification.ReadByTeacherIdSpecification(teacherUserId));

            if (courses.Count == 0)
                return log;

            var courseIds = courses.Select(c => c.Id).ToList();
            var enrollments = await _enrollmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadByCourseIdsSpecification(courseIds));

            if (enrollments.Count == 0)
                return log;

            var enrollmentIds = enrollments.Select(e => e.Id).ToList();
            var payments = await _paymentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Payments.Specification.ReadPaymentsByEnrollmentIdsSpecification(enrollmentIds));

            var byEnrollment = enrollments.ToDictionary(e => e.Id);

            log.Payments = payments.Select(payment =>
            {
                byEnrollment.TryGetValue(payment.EnrollmentId, out var enrollment);

                return new TeacherPaymentRow
                {
                    PaymentId = payment._PaymentId,
                    InvoiceNumber = InvoiceNumber(payment),
                    CourseId = enrollment?.Course?._CourseId ?? Guid.Empty,
                    CourseTitle = enrollment?.Course?.Title ?? string.Empty,
                    StudentName = enrollment?.Student?.User?.FullName ?? string.Empty,
                    Amount = payment.Amount,
                    Currency = payment.Currency,
                    Status = payment.Status.ToString().ToLowerInvariant(),
                    Provider = payment.Provider,
                    InvoiceUrl = payment.PaymentUrl,
                    CreatedOn = payment.CreatedOn,
                    PaidAt = payment.PaidAt,
                    FailureReason = payment.FailureReason
                };
            }).ToList();

            return log;
        }

        private static string InvoiceNumber(PaymentEntity payment)
        {
            if (!string.IsNullOrWhiteSpace(payment.ProviderReference))
                return payment.ProviderReference!;

            var id = payment._PaymentId.ToString();
            return id.Length > 8 ? id.Substring(0, 8) : id;
        }

        private static string ArabicMonths(int months)
        {
            if (months == 1) return "شهر";
            if (months == 2) return "شهرين";
            return months <= 10 ? "شهور" : "شهر";
        }

        public async Task<List<StudentInvoiceRow>> ReadMyInvoicesAsync(Guid studentProfileGuid)
        {
            if (studentProfileGuid == Guid.Empty)
                throw new ResultException("student id is required", (int)HttpStatusCode.BadRequest);

            var student = await _studentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Student.Specefication.ReadByIdSpecification(studentProfileGuid));

            if (student == null)
                throw new ResultException("the student is not found", (int)HttpStatusCode.NotFound);

            var enrollments = await _enrollmentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadByStudentIdSpecification(student.Id));

            if (enrollments.Count == 0)
                return new List<StudentInvoiceRow>();

            var ids = enrollments.Select(e => e.Id).ToList();
            var payments = await _paymentRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Payments.Specification.ReadPaymentsByEnrollmentIdsSpecification(ids));

            return payments.Select(payment => new StudentInvoiceRow
            {
                PaymentId = payment._PaymentId,
                InvoiceNumber = InvoiceNumber(payment),
                CourseId = payment.Enrollment?.Course?._CourseId ?? Guid.Empty,
                CourseTitle = payment.Enrollment?.Course?.Title ?? string.Empty,
                Amount = payment.Amount,
                Currency = payment.Currency,
                Status = payment.Status.ToString().ToLowerInvariant(),
                InvoiceUrl = payment.PaymentUrl,
                CreatedOn = payment.CreatedOn,
                PaidAt = payment.PaidAt,
                FailureReason = payment.FailureReason
            }).ToList();
        }

        public PaymentPolicyResult ReadPolicy()
        {
            var months = _settings.DefaultSubscriptionMonths;
            var durationText = months > 0
                ? $"اشتراك لمدة {months} {ArabicMonths(months)}"
                : "اشتراك بدون تاريخ انتهاء";

            var baseUrl = _settings.Fawaterak?.BaseUrl ?? string.Empty;
            var mode = baseUrl.Contains("staging", StringComparison.OrdinalIgnoreCase)
                       || baseUrl.Contains("sandbox", StringComparison.OrdinalIgnoreCase)
                ? "test"
                : "live";

            var configured = !string.IsNullOrWhiteSpace(_settings.Fawaterak?.ClientId)
                             && !_settings.Fawaterak!.ClientId.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase)
                             && !string.IsNullOrWhiteSpace(_settings.Fawaterak.ClientSecret)
                             && !_settings.Fawaterak.ClientSecret.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase);

            return new PaymentPolicyResult
            {
                SubscriptionDurationMonths = months,
                DurationText = durationText,
                RefundPolicyText = _settings.RefundPolicyText ?? string.Empty,
                Currency = string.IsNullOrWhiteSpace(_settings.Currency) ? "EGP" : _settings.Currency,
                Provider = _paymentProvider.Name,
                Mode = mode,
                ProviderConfigured = configured
            };
        }

        private async Task ActivateEnrollmentAsync(PaymentEntity payment)
        {
            var enrollment = await _enrollmentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Enrollment.Specefication.ReadEnrollmentByIdSpecification(payment.EnrollmentId));

            if (enrollment == null)
                return;

            var now = DateTimeOffset.Now;
            var endsAt = EndsAt(now);

            if (enrollment.Status != EnrollmentStatus.Active)
            {
                enrollment.Status = EnrollmentStatus.Active;
                enrollment.AmountPaid = payment.Amount;
                enrollment.EnrolledAt = now;
                enrollment.ExpiresAt = endsAt;
                enrollment.ModifiedOn = now;
                await _enrollmentRepo.UpdateAsync(enrollment);
            }

            var existingPeriod = await _periodRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Subscriptions.Specification.ReadActiveByEnrollmentIdSpecification(enrollment.Id));

            if (existingPeriod == null)
                await AddPeriodAsync(enrollment.Id, enrollment.SubscriptionType, payment.Amount, now, payment.CreatedBy);
        }

        private async Task AddPeriodAsync(int enrollmentId, SubscriptionType subscriptionType, decimal price, DateTimeOffset startsAt, Guid createdBy)
        {
            var period = new PeriodEntity(enrollmentId, subscriptionType, price, startsAt, EndsAt(startsAt), createdBy);
            await _periodRepo.AddAsync(period);
        }

        private async Task<PaymentEntity?> FindPaymentAsync(string? payLoad, string? transactionKey)
        {
            // pay_load is echoed on the webhook, so the payment id we sent comes straight back.
            var paymentGuid = ReadPaymentIdFromPayLoad(payLoad);

            if (paymentGuid.HasValue)
            {
                var byId = await _paymentRepo.FirstOrDefaultAsync(
                    new CleanArchitecture.Core.Entites.Payments.Specification.ReadPaymentByIdSpecification(paymentGuid.Value));

                if (byId != null)
                    return byId;
            }

            if (string.IsNullOrWhiteSpace(transactionKey))
                return null;

            return await _paymentRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Payments.Specification.ReadPaymentByProviderReferenceSpecification(transactionKey));
        }

        private static Guid? ReadPaymentIdFromPayLoad(string? payLoad)
        {
            if (string.IsNullOrWhiteSpace(payLoad))
                return null;

            try
            {
                using var document = JsonDocument.Parse(payLoad);
                var value = GetString(document.RootElement, "payment_id");
                return Guid.TryParse(value, out var paymentId) ? paymentId : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Accepts a signature made with either configured key (WebhookHashKey or WebhookHashKeyAlt)
        /// and records which one matched. TEMPORARY: when a real payment confirms which key Fawaterak
        /// actually signs with, keep that one and remove the other.
        /// </summary>
        private bool IsSignatureValid(string? transactionId, string? transactionKey, string? paymentMethod, string? signature)
        {
            var primary = _settings.Fawaterak?.WebhookHashKey;
            var alternate = _settings.Fawaterak?.WebhookHashKeyAlt;

            var primaryUsable = IsUsableSecret(primary);
            var alternateUsable = IsUsableSecret(alternate);

            if (!primaryUsable && !alternateUsable)
            {
                // Without a vendor key nobody can prove the call came from Fawaterak.
                return _settings.AllowUnsignedWebhooks;
            }

            if (string.IsNullOrWhiteSpace(signature))
                return false;

            var stringToSign = $"TransactionId={transactionId}&TransactionKey={transactionKey}&PaymentMethod={paymentMethod}";
            var given = signature.Trim().ToLowerInvariant();

            if (primaryUsable && SignatureMatches(primary!, stringToSign, given))
            {
                _logger?.LogInformation("Fawaterak webhook signature matched WebhookHashKey (primary).");
                return true;
            }

            if (alternateUsable && SignatureMatches(alternate!, stringToSign, given))
            {
                _logger?.LogInformation("Fawaterak webhook signature matched WebhookHashKeyAlt (alternate).");
                return true;
            }

            _logger?.LogWarning("Fawaterak webhook signature did not match either configured key.");
            return false;
        }

        private static bool IsUsableSecret(string? secret)
        {
            return !string.IsNullOrWhiteSpace(secret)
                   && !secret.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool SignatureMatches(string secret, string stringToSign, string given)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(stringToSign))).ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(given));
        }

        private DateTimeOffset? EndsAt(DateTimeOffset startsAt)
        {
            return _settings.DefaultSubscriptionMonths > 0
                ? startsAt.AddMonths(_settings.DefaultSubscriptionMonths)
                : null;
        }

        private static SubscriptionType MapSubscriptionType(CourseType courseType)
        {
            return courseType switch
            {
                CourseType.OfflineCenterOnly => SubscriptionType.Offline,
                CourseType.Hybrid => SubscriptionType.Hybrid,
                _ => SubscriptionType.Online
            };
        }

        private static PaymentMethod? MapMethod(string? gatewayMethod)
        {
            if (string.IsNullOrWhiteSpace(gatewayMethod))
                return null;

            var value = gatewayMethod.ToLowerInvariant();

            if (value.Contains("fawry")) return PaymentMethod.Fawry;
            if (value.Contains("wallet")) return PaymentMethod.Wallet;
            if (value.Contains("bank") || value.Contains("transfer")) return PaymentMethod.BankTransfer;

            return PaymentMethod.Card;
        }

        private static (string FirstName, string LastName) SplitName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return ("Student", "Bawabtk");

            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            return parts.Length == 1
                ? (parts[0], "Bawabtk")
                : (parts[0], string.Join(' ', parts.Skip(1)));
        }

        private static string? Trim(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            return value.Length <= maxLength ? value : value[..maxLength];
        }

        private static string? GetString(JsonElement element, string name)
        {
            if (!element.TryGetProperty(name, out var value))
                return null;

            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.ToString(),
                _ => null
            };
        }

        private static decimal? GetDecimal(JsonElement element, string name)
        {
            var value = GetString(element, name);

            return decimal.TryParse(value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }
    }
}
