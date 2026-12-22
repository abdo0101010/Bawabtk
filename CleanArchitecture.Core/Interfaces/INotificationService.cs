using CleanArchitecture.Core.Entites;

namespace CleanArchitecture.Core.Interfaces
{
    public interface INotificationService
    {
        /// <summary>Queues an absence alert for every absent student of one session.</summary>
        Task<List<NotificationLogResult>> SendAbsenceAsync(Guid callerUserGuid, Guid sessionId);

        /// <summary>Queues the exam result notification for the student's guardian.</summary>
        Task<NotificationLogResult> SendExamResultAsync(Guid callerUserGuid, Guid examResultId);

        /// <summary>Queues a monthly summary for one student.</summary>
        Task<NotificationLogResult> SendMonthlySummaryAsync(Guid callerUserGuid, Guid studentGuid);

        /// <summary>Recent notification rows for the students of this teacher.</summary>
        Task<List<NotificationLogResult>> ReadLogsAsync(Guid callerUserGuid, Guid? studentGuid);
    }
}
