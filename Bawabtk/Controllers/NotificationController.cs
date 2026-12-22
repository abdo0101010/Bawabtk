using Bawabtk.Security;
using CleanArchitecture.Core.Entites;
using CleanArchitecture.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// Notifications: the teacher triggers them for his own sessions, results and students, and
    /// reads the log of what was queued. Each message is one AutomatedNotificationLogs row.
    /// </summary>
    [ApiController]
    [Route("Notification")]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        /// <summary>Absence alerts for every absent student of one session.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpPost("Absence/{sessionId:guid}")]
        public async Task<IActionResult> SendAbsence(Guid sessionId, CancellationToken cancellationToken = default)
        {
            if (!await HttpContext.Guard().TeacherOwnsSessionAsync(sessionId))
                return Forbid();

            var result = await _notificationService.SendAbsenceAsync(HttpContext.Guard().CallerId, sessionId);

            return Ok(new
            {
                count = result.Count,
                messages = result
            });
        }

        /// <summary>The exam result notification for the student's guardian.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpPost("ExamResult/{examResultId:guid}")]
        public async Task<IActionResult> SendExamResult(Guid examResultId, CancellationToken cancellationToken = default)
        {
            if (!await HttpContext.Guard().TeacherOwnsResultAsync(examResultId))
                return Forbid();

            var result = await _notificationService.SendExamResultAsync(HttpContext.Guard().CallerId, examResultId);

            return Ok(result);
        }

        /// <summary>A summary of the last 30 days for one student.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpPost("MonthlySummary/{studentId:guid}")]
        public async Task<IActionResult> SendMonthlySummary(Guid studentId, CancellationToken cancellationToken = default)
        {
            if (!await HttpContext.Guard().TeacherTeachesStudentAsync(studentId))
                return Forbid();

            var result = await _notificationService.SendMonthlySummaryAsync(HttpContext.Guard().CallerId, studentId);

            return Ok(result);
        }

        /// <summary>What has been queued or sent, for the students of this teacher.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpGet("Log")]
        public async Task<IActionResult> ReadLog([FromQuery] Guid? studentId, CancellationToken cancellationToken = default)
        {
            var result = await _notificationService.ReadLogsAsync(HttpContext.Guard().CallerId, studentId);

            return Ok(result);
        }
    }
}
