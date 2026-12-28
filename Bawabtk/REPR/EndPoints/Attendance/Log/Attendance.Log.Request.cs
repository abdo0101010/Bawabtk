using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Attendance.Log
{
    public class AttendanceLogRequest
    {
        /// <summary>Optional day filter, yyyy-MM-dd. Empty means every day, newest first.</summary>
        [FromQuery]
        public string? Date { get; set; }

        [FromQuery]
        public int? Take { get; set; }
    }
}
