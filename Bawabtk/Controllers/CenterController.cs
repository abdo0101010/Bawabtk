using Bawabtk.Security;
using CleanArchitecture.Core.Interfaces;
using CleanArchitecture.Shared.Contract.CenterImplemention;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bawabtk.Controllers
{
    /// <summary>
    /// Centers, rooms and teacher assistants. Management is for teachers only; a center or a
    /// room is edited by the teacher who created it, and a session is moved by the teacher who
    /// owns its course.
    /// </summary>
    [ApiController]
    public class CenterController : ControllerBase
    {
        private readonly ICenterService _centerService;

        public CenterController(ICenterService centerService)
        {
            _centerService = centerService;
        }

        /// <summary>All centers, with how many rooms each one has.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpGet("Center")]
        public async Task<IActionResult> ReadCenters(CancellationToken cancellationToken = default)
        {
            return Ok(await _centerService.ReadCentersAsync());
        }

        [Authorize(Roles = "Teacher")]
        [HttpGet("Center/{centerId:guid}")]
        public async Task<IActionResult> ReadCenter(Guid centerId, CancellationToken cancellationToken = default)
        {
            return Ok(await _centerService.ReadCenterAsync(centerId));
        }

        [Authorize(Roles = "Teacher")]
        [HttpPost("Center")]
        public async Task<IActionResult> CreateCenter([FromBody] CenterOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var result = await _centerService.CreateCenterAsync(HttpContext.Guard().CallerId, new CenterUpdate
            {
                Name = body.Name,
                Address = body.Address,
                PhoneNumber = body.PhoneNumber
            });

            return Ok(result);
        }

        [Authorize(Roles = "Teacher")]
        [HttpPut("Center/{centerId:guid}")]
        public async Task<IActionResult> UpdateCenter(Guid centerId, [FromBody] CenterOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsCenterAsync(centerId))
                return Forbid();

            var result = await _centerService.UpdateCenterAsync(guard.CallerId, centerId, new CenterUpdate
            {
                Name = body.Name,
                Address = body.Address,
                PhoneNumber = body.PhoneNumber
            });

            return Ok(result);
        }

        [Authorize(Roles = "Teacher")]
        [HttpDelete("Center/{centerId:guid}")]
        public async Task<IActionResult> DeleteCenter(Guid centerId, CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsCenterAsync(centerId))
                return Forbid();

            await _centerService.DeleteCenterAsync(guard.CallerId, centerId);

            return Ok(new { message = "the center has been deleted" });
        }

        [Authorize(Roles = "Teacher")]
        [HttpGet("Center/{centerId:guid}/Room")]
        public async Task<IActionResult> ReadRooms(Guid centerId, CancellationToken cancellationToken = default)
        {
            return Ok(await _centerService.ReadRoomsAsync(centerId));
        }

        [Authorize(Roles = "Teacher")]
        [HttpPost("Center/{centerId:guid}/Room")]
        public async Task<IActionResult> CreateRoom(Guid centerId, [FromBody] RoomOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsCenterAsync(centerId))
                return Forbid();

            var result = await _centerService.CreateRoomAsync(guard.CallerId, centerId, new RoomUpdate
            {
                Name = body.Name,
                Capacity = body.Capacity
            });

            return Ok(result);
        }

        [Authorize(Roles = "Teacher")]
        [HttpPut("Room/{roomId:guid}")]
        public async Task<IActionResult> UpdateRoom(Guid roomId, [FromBody] RoomOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsRoomAsync(roomId))
                return Forbid();

            var result = await _centerService.UpdateRoomAsync(guard.CallerId, roomId, new RoomUpdate
            {
                Name = body.Name,
                Capacity = body.Capacity
            });

            return Ok(result);
        }

        [Authorize(Roles = "Teacher")]
        [HttpDelete("Room/{roomId:guid}")]
        public async Task<IActionResult> DeleteRoom(Guid roomId, CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsRoomAsync(roomId))
                return Forbid();

            await _centerService.DeleteRoomAsync(guard.CallerId, roomId);

            return Ok(new { message = "the room has been deleted" });
        }

        /// <summary>Points an offline session at one of the teacher's rooms.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpPut("OfflineSession/{sessionId:guid}/Location")]
        public async Task<IActionResult> LinkSessionLocation(Guid sessionId, [FromBody] SessionLocationOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsSessionAsync(sessionId))
                return Forbid();

            await _centerService.LinkSessionLocationAsync(guard.CallerId, sessionId, body.CenterId, body.RoomId);

            return Ok(new { message = "the session has been moved to the room" });
        }

        /// <summary>The assistants of the signed-in teacher.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpGet("Teacher/Assistant")]
        public async Task<IActionResult> ReadAssistants(CancellationToken cancellationToken = default)
        {
            return Ok(await _centerService.ReadAssistantsAsync(HttpContext.Guard().CallerId));
        }

        /// <summary>Assigns an existing assistant account, or creates a new assistant account.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpPost("Teacher/Assistant")]
        public async Task<IActionResult> AssignAssistant([FromBody] AssistantOperationContract body, CancellationToken cancellationToken = default)
        {
            if (body == null)
                return BadRequest(new { message = "cannot send an empty request" });

            var result = await _centerService.AssignAssistantAsync(HttpContext.Guard().CallerId, new AssistantAssignment
            {
                AssistantUserId = body.AssistantUserId,
                FullName = body.FullName,
                PhoneNumber = body.PhoneNumber,
                Email = body.Email,
                Password = body.Password
            });

            return Ok(result);
        }

        /// <summary>Stops working with an assistant. The account itself stays.</summary>
        [Authorize(Roles = "Teacher")]
        [HttpDelete("Teacher/Assistant/{teacherAssistantId:guid}")]
        public async Task<IActionResult> RemoveAssistant(Guid teacherAssistantId, CancellationToken cancellationToken = default)
        {
            var guard = HttpContext.Guard();

            if (!await guard.TeacherOwnsAssistantLinkAsync(teacherAssistantId))
                return Forbid();

            await _centerService.RemoveAssistantAsync(guard.CallerId, teacherAssistantId);

            return Ok(new { message = "the assistant has been removed" });
        }
    }
}
