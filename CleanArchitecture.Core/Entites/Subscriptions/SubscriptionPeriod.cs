using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Core.Entites.Subscriptions
{
    public class SubscriptionPeriod : BaseEntity
    {
        public Guid _SubscriptionPeriodId { get; set; }
        public int EnrollmentId { get; set; } // FK -> Enrollment.Id
        public SubscriptionType SubscriptionType { get; set; }
        public SubscriptionStatus Status { get; set; }
        public DateTimeOffset StartsAt { get; set; }
        public DateTimeOffset? EndsAt { get; set; }
        public decimal Price { get; set; }

        // Relations
        public CleanArchitecture.Core.Entites.Enrollment.Enrollment Enrollment { get; set; } = null!;

        public SubscriptionPeriod() { } // ef core ctor

        public SubscriptionPeriod(int enrollmentId,
                                  SubscriptionType subscriptionType,
                                  decimal price,
                                  DateTimeOffset startsAt,
                                  DateTimeOffset? endsAt,
                                  Guid createdBy)
        {
            _SubscriptionPeriodId = Guid.NewGuid();
            EnrollmentId = enrollmentId;
            SubscriptionType = subscriptionType;
            Price = price;
            StartsAt = startsAt;
            EndsAt = endsAt;
            Status = SubscriptionStatus.Active;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
