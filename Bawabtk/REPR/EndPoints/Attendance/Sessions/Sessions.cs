using Bawabtk.Security;
using CleanArchitecture.Service.Factories;
using CleanArchitecture.Shared.Contract.AttendanceImplemention;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Attendance.Sessions
{
    /// <summary>
    /// The sessions the signed-in teacher (or assistant) can scan into, newest first.
    /// GET /Attendance/Sessions?status=all|open|closed&amp;take=50
    /// </summary>
    [Authorize(Roles = "Teacher,Assistant")]
    public class Sessions(AttendanceFactory<AttendanceOperationContract, AttendanceContract> factory)
        : EndpointsAsync.WithRequest<SessionListRequest>.WithActionResult<List<SessionResponse>>
    {
        private readonly AttendanceFactory<AttendanceOperationContract, AttendanceContract> _factory = factory;

        [HttpGet(Route.AttendanceRoutes.Sessions)]
        public override async Task<ActionResult<List<SessionResponse>>> HandleAsync(
            SessionListRequest request,
            CancellationToken cancellationToken = default)
        {
            var attendanceService = _factory.Build();
            var callerId = HttpContext.Guard().CallerId;

            var rows = await attendanceService.ReadSessionsAsync(callerId, request?.Status, request?.Take ?? 50);

            var response = rows.Select(s => new SessionResponse
            {
                SessionId = s.SessionId,
                Title = s.Title,
                CourseTitle = s.CourseTitle,
                CenterName = s.CenterName,
                RoomNumber = s.RoomNumber,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Status = s.Status,
                PresentCount = s.PresentCount,
                LateCount = s.LateCount,
                AbsentCount = s.AbsentCount,
                IsOpen = s.IsOpen
            }).ToList();

            return Ok(response);
        }
    }
}
