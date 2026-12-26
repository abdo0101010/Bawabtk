using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Attendance.Sessions
{
    /// <summary>Query for the session picker: status=all|open|closed, take defaults to 50.</summary>
    public class SessionListRequest
    {
        [FromQuery]
        public string? Status { get; set; }

        [FromQuery]
        public int? Take { get; set; }
    }
}
