using Bawabtk.Security;
using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.AttendanceImplemention;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Attendance.Log
{
    /// <summary>
    /// The real attendance log: one row per student recorded on a session, with the student's name,
    /// his barcode, the session, the date and the time, plus how many students are marked present
    /// today. This is the screen's own data source; it never reads the notification log.
    /// GET /Attendance/Log?date=yyyy-MM-dd&amp;take=200
    /// </summary>
    [Authorize(Roles = "Teacher,Assistant")]
    public class Log(AttendanceFactory<AttendanceOperationContract, AttendanceContract> factory)
        : EndpointsAsync.WithRequest<AttendanceLogRequest>.WithActionResult<AttendanceLogResponse>
    {
        private readonly AttendanceFactory<AttendanceOperationContract, AttendanceContract> _factory = factory;

        [HttpGet(Route.AttendanceRoutes.Log)]
        public override async Task<ActionResult<AttendanceLogResponse>> HandleAsync(
            AttendanceLogRequest request,
            CancellationToken cancellationToken = default)
        {
            var attendanceService = _factory.Build();
            var callerId = HttpContext.Guard().CallerId;

            var log = await attendanceService.ReadLogAsync(callerId, request?.Date, request?.Take ?? 200);

            return Ok(new AttendanceLogResponse
            {
                Today = log.Today,
                TodayPresentCount = log.TodayPresentCount,
                TodayLateCount = log.TodayLateCount,
                Records = log.Records.Select(r => new AttendanceLogRow
                {
                    AttendanceId = r.AttendanceId,
                    StudentName = r.StudentName,
                    StudentProfileGuid = r.StudentProfileGuid,
                    Barcode = r.Barcode,
                    SessionId = r.SessionId,
                    SessionTitle = r.SessionTitle,
                    CourseTitle = r.CourseTitle,
                    ScannedAt = r.ScannedAt,
                    Date = r.Date,
                    Time = r.Time,
                    Status = r.Status
                }).ToList()
            });
        }
    }
}
