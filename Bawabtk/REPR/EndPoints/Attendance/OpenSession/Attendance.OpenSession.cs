using Bawabtk.Security;
using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.AttendanceImplemention;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Attendance.OpenSession
{
    /// <summary>
    /// Opens (or creates and opens) the session the scanner scans into.
    /// POST /Attendance/Sessions/Open?courseId=GUID&amp;date=yyyy-MM-dd&amp;title=...&amp;centerId=..&amp;roomId=..
    /// Answers the same shape as GET /Attendance/Sessions, so the screen can use one row type.
    /// </summary>
    [Authorize(Roles = "Teacher,Assistant")]
    public class OpenSession(AttendanceFactory<AttendanceOperationContract, AttendanceContract> factory)
        : EndpointsAsync.WithRequest<OpenSessionRequest>.WithActionResult<OpenSessionResponse>
    {
        private readonly AttendanceFactory<AttendanceOperationContract, AttendanceContract> _factory = factory;

        [HttpPost(Route.AttendanceRoutes.OpenSession)]
        public override async Task<ActionResult<OpenSessionResponse>> HandleAsync(
            OpenSessionRequest request,
            CancellationToken cancellationToken = default)
        {
            var attendanceService = _factory.Build();
            var callerId = HttpContext.Guard().CallerId;

            var session = await attendanceService.OpenSessionAsync(
                callerId,
                request?.CourseId ?? Guid.Empty,
                request?.Date,
                request?.Title,
                request?.CenterId,
                request?.RoomId);

            return Ok(new OpenSessionResponse
            {
                SessionId = session.SessionId,
                Title = session.Title,
                CourseTitle = session.CourseTitle,
                CenterName = session.CenterName,
                RoomNumber = session.RoomNumber,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                Status = session.Status,
                PresentCount = session.PresentCount,
                LateCount = session.LateCount,
                AbsentCount = session.AbsentCount,
                IsOpen = session.IsOpen
            });
        }
    }
}
