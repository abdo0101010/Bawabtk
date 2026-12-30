using System.Text.Json.Serialization;
using Bawabtk.Security;
using CleanArchitecture.Core.Entites.Staff;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Endpoints.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.REPR.EndPoints.Staff.Permissions
{
    /// <summary>One permission the teacher wants the assistant to have.</summary>
    public class StaffPermissionItem
    {
        // Accepts both shapes the screen may send: the number (2) and the name ("Students"),
        // so a frontend that reads the response and sends it back does not get a 400.
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public StaffScope Scope { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public StaffLevel Level { get; set; }
    }

    /// <summary>Who to change, and what their permissions should be.</summary>
    public class StaffPermissionsRequest
    {
        public Guid UserId { get; set; }
        public List<StaffPermissionItem> Permissions { get; set; } = new();
    }

    /// <summary>Grants or lowers one assistant's permissions; every change is written to the audit log.</summary>
    [Authorize(Roles = "Teacher,SuperAdmin")]
    public class StaffPermissions(IStaffService staffService, IAccessGuard accessGuard)
        : EndpointsAsync.WithRequest<StaffPermissionsRequest>.WithActionResult<StaffMemberResult>
    {
        private readonly IStaffService _staffService = staffService;
        private readonly IAccessGuard _accessGuard = accessGuard;

        [HttpPost(Route.StaffRoutes.Permissions)]
        public override async Task<ActionResult<StaffMemberResult>> HandleAsync(StaffPermissionsRequest request, CancellationToken cancellationToken = default)
        {
            var teacherUserId = await _accessGuard.CallerUserIdAsync();

            var commands = request.Permissions
                .Select(p => new StaffPermissionCommand { Scope = p.Scope, Level = p.Level })
                .ToList();

            return Ok(await _staffService.SetPermissionsAsync(teacherUserId, _accessGuard.CallerId, request.UserId, commands));
        }
    }
}
