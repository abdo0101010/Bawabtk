using System.Net;
using CleanArchitecture.Core.Entites.Centers;
using CleanArchitecture.Core.Interfaces;
using huzcodes.Extensions.Exceptions;
using huzcodes.Persistence.Interfaces.Repositories;
using static CleanArchitecture.Core.Entites.Enums;
using CenterEntity = CleanArchitecture.Core.Entites.Centers.Center;
using OfflineSessionEntity = CleanArchitecture.Core.Entites.OfflineSession.OfflineSession;
using RoomEntity = CleanArchitecture.Core.Entites.Centers.Room;
using TeacherAssistantEntity = CleanArchitecture.Core.Entites.TeacherAssistants.TeacherAssistant;
using UserEntity = CleanArchitecture.Core.Entites.Users.User;

namespace CleanArchitecture.Service.Services.Center
{
    /// <summary>
    /// Centers, their rooms, and the assistant accounts a teacher works with. A center belongs
    /// to the teacher who created it: only he edits or deletes it.
    /// </summary>
    public class CenterService(
        IRepository<CenterEntity> centerRepo,
        IRepository<RoomEntity> roomRepo,
        IRepository<OfflineSessionEntity> sessionRepo,
        IRepository<TeacherAssistantEntity> assistantLinkRepo,
        IRepository<UserEntity> userRepo) : ICenterService
    {
        private const int MinAssistantPasswordLength = 6;

        private readonly IRepository<CenterEntity> _centerRepo = centerRepo;
        private readonly IRepository<RoomEntity> _roomRepo = roomRepo;
        private readonly IRepository<OfflineSessionEntity> _sessionRepo = sessionRepo;
        private readonly IRepository<TeacherAssistantEntity> _assistantLinkRepo = assistantLinkRepo;
        private readonly IRepository<UserEntity> _userRepo = userRepo;

        public async Task<List<CenterResult>> ReadCentersAsync()
        {
            var centers = await _centerRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadAllCentersSpecification());

            return centers.Select(Map).ToList();
        }

        public async Task<CenterResult> ReadCenterAsync(Guid centerId)
        {
            var center = await ReadCenterEntityAsync(centerId);

            return Map(center);
        }

        public async Task<CenterResult> CreateCenterAsync(Guid callerUserGuid, CenterUpdate request)
        {
            var name = RequireName(request?.Name);

            var center = new CenterEntity(name, callerUserGuid, Trim(request!.Address), Trim(request.PhoneNumber));

            var saved = await _centerRepo.AddAsync(center);

            return Map(saved);
        }

        public async Task<CenterResult> UpdateCenterAsync(Guid callerUserGuid, Guid centerId, CenterUpdate request)
        {
            var center = await ReadCenterEntityAsync(centerId);

            EnsureCreator(center.CreatedBy, callerUserGuid, "this center belongs to another teacher");

            var name = RequireName(request?.Name);

            center.Name = name;
            center.Address = Trim(request!.Address);
            center.PhoneNumber = Trim(request.PhoneNumber);
            center.ModifiedOn = DateTimeOffset.Now;
            center.ModifiedBy = callerUserGuid;

            await _centerRepo.UpdateAsync(center);

            return Map(center);
        }

        public async Task DeleteCenterAsync(Guid callerUserGuid, Guid centerId)
        {
            var center = await ReadCenterEntityAsync(centerId);

            EnsureCreator(center.CreatedBy, callerUserGuid, "this center belongs to another teacher");

            // Rooms cascade on delete, but a session that points at one of them does not,
            // so the rooms are removed deliberately, one by one.
            if (center.Rooms.Count > 0)
                throw new ResultException("delete the rooms of this center first", (int)HttpStatusCode.BadRequest);

            await _centerRepo.DeleteAsync(center);
        }

        public async Task<List<RoomResult>> ReadRoomsAsync(Guid centerId)
        {
            var center = await ReadCenterEntityAsync(centerId);

            var rooms = await _roomRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadRoomsByCenterIdSpecification(center.Id));

            return rooms.Select(Map).ToList();
        }

        public async Task<RoomResult> CreateRoomAsync(Guid callerUserGuid, Guid centerId, RoomUpdate request)
        {
            var center = await ReadCenterEntityAsync(centerId);

            EnsureCreator(center.CreatedBy, callerUserGuid, "this center belongs to another teacher");

            var name = RequireName(request?.Name);

            await EnsureRoomNameIsFreeAsync(center.Id, name, null);

            var room = new RoomEntity(center.Id, name, callerUserGuid, request!.Capacity);

            var saved = await _roomRepo.AddAsync(room);

            saved.Center = center;

            return Map(saved);
        }

        public async Task<RoomResult> UpdateRoomAsync(Guid callerUserGuid, Guid roomId, RoomUpdate request)
        {
            var room = await ReadRoomEntityAsync(roomId);

            EnsureCreator(room.Center.CreatedBy, callerUserGuid, "this room belongs to another teacher");

            var name = RequireName(request?.Name);

            await EnsureRoomNameIsFreeAsync(room.CenterId, name, room.Id);

            room.Name = name;
            room.Capacity = request!.Capacity;
            room.ModifiedOn = DateTimeOffset.Now;
            room.ModifiedBy = callerUserGuid;

            await _roomRepo.UpdateAsync(room);

            return Map(room);
        }

        public async Task DeleteRoomAsync(Guid callerUserGuid, Guid roomId)
        {
            var room = await ReadRoomEntityAsync(roomId);

            EnsureCreator(room.Center.CreatedBy, callerUserGuid, "this room belongs to another teacher");

            var sessions = await _sessionRepo.ListAsync(
                new CleanArchitecture.Core.Entites.OfflineSession.Specefication.ReadByRoomIdSpecification(room.Id));

            if (sessions.Count > 0)
                throw new ResultException("this room is used by sessions, move them first", (int)HttpStatusCode.BadRequest);

            await _roomRepo.DeleteAsync(room);
        }

        public async Task LinkSessionLocationAsync(Guid callerUserGuid, Guid sessionId, Guid centerId, Guid roomId)
        {
            if (sessionId == Guid.Empty)
                throw new ResultException("session id is required", (int)HttpStatusCode.BadRequest);

            var session = await _sessionRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.OfflineSession.Specefication.ReadByIdSpecification(sessionId));

            if (session == null)
                throw new ResultException("the session is not found", (int)HttpStatusCode.NotFound);

            var center = await ReadCenterEntityAsync(centerId);
            var room = await ReadRoomEntityAsync(roomId);

            if (room.CenterId != center.Id)
                throw new ResultException("this room is not inside that center", (int)HttpStatusCode.BadRequest);

            // The session keeps the readable names too, so the old screens keep working.
            session.CenterId = center.Id;
            session.RoomId = room.Id;
            session.CenterName = center.Name;
            session.RoomNumber = room.Name;
            session.ModifiedOn = DateTimeOffset.Now;
            session.ModifiedBy = callerUserGuid;

            await _sessionRepo.UpdateAsync(session);
        }

        public async Task<List<AssistantResult>> ReadAssistantsAsync(Guid callerUserGuid)
        {
            var teacher = await ReadUserAsync(callerUserGuid);

            var links = await _assistantLinkRepo.ListAsync(
                new CleanArchitecture.Core.Entites.TeacherAssistants.Specification.ReadActiveByTeacherIdSpecification(teacher.Id));

            return links.Select(Map).ToList();
        }

        public async Task<AssistantResult> AssignAssistantAsync(Guid callerUserGuid, AssistantAssignment request)
        {
            if (request == null)
                throw new ResultException("cannot send an empty request", (int)HttpStatusCode.BadRequest);

            var teacher = await ReadUserAsync(callerUserGuid);

            var assistant = request.AssistantUserId.HasValue && request.AssistantUserId.Value != Guid.Empty
                ? await ReadAssistantUserAsync(request.AssistantUserId.Value)
                : await CreateAssistantUserAsync(request, callerUserGuid);

            var existing = await _assistantLinkRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.TeacherAssistants.Specification.ReadByTeacherAndAssistantSpecification(teacher.Id, assistant.Id));

            // Linking the same assistant twice reactivates the old row instead of breaking the
            // unique index on (TeacherId, AssistantUserId).
            if (existing != null)
            {
                if (existing.IsActive)
                    throw new ResultException("this assistant is already assigned to you", (int)HttpStatusCode.BadRequest);

                existing.IsActive = true;
                existing.ModifiedOn = DateTimeOffset.Now;
                existing.ModifiedBy = callerUserGuid;

                await _assistantLinkRepo.UpdateAsync(existing);

                existing.AssistantUser = assistant;

                return Map(existing);
            }

            var link = new TeacherAssistantEntity(teacher.Id, assistant.Id, callerUserGuid);

            var saved = await _assistantLinkRepo.AddAsync(link);

            saved.AssistantUser = assistant;

            return Map(saved);
        }

        public async Task RemoveAssistantAsync(Guid callerUserGuid, Guid teacherAssistantId)
        {
            if (teacherAssistantId == Guid.Empty)
                throw new ResultException("assistant link id is required", (int)HttpStatusCode.BadRequest);

            var teacher = await ReadUserAsync(callerUserGuid);

            var link = await _assistantLinkRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.TeacherAssistants.Specification.ReadTeacherAssistantByIdSpecification(teacherAssistantId));

            if (link == null)
                throw new ResultException("this assistant link is not found", (int)HttpStatusCode.NotFound);

            if (link.TeacherId != teacher.Id)
                throw new ResultException("this assistant is not one of yours", (int)HttpStatusCode.Forbidden);

            // The link is deactivated, not deleted: the account and its history stay.
            link.IsActive = false;
            link.ModifiedOn = DateTimeOffset.Now;
            link.ModifiedBy = callerUserGuid;

            await _assistantLinkRepo.UpdateAsync(link);
        }

        private async Task<CenterEntity> ReadCenterEntityAsync(Guid centerId)
        {
            if (centerId == Guid.Empty)
                throw new ResultException("center id is required", (int)HttpStatusCode.BadRequest);

            var center = await _centerRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadCenterByIdSpecification(centerId));

            if (center == null)
                throw new ResultException("the center is not found", (int)HttpStatusCode.NotFound);

            return center;
        }

        private async Task<RoomEntity> ReadRoomEntityAsync(Guid roomId)
        {
            if (roomId == Guid.Empty)
                throw new ResultException("room id is required", (int)HttpStatusCode.BadRequest);

            var room = await _roomRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadRoomByIdSpecification(roomId));

            if (room == null)
                throw new ResultException("the room is not found", (int)HttpStatusCode.NotFound);

            if (room.Center == null)
                throw new ResultException("the room is not attached to a center", (int)HttpStatusCode.BadRequest);

            return room;
        }

        private async Task<UserEntity> ReadUserAsync(Guid userGuid)
        {
            if (userGuid == Guid.Empty)
                throw new ResultException("the caller is not known", (int)HttpStatusCode.Unauthorized);

            var user = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByGuidWithProfilesSpecification(userGuid));

            if (user == null)
                throw new ResultException("the account is not found", (int)HttpStatusCode.NotFound);

            return user;
        }

        private async Task<UserEntity> ReadAssistantUserAsync(Guid assistantUserGuid)
        {
            var assistant = await ReadUserAsync(assistantUserGuid);

            if (assistant.Role != UserRole.Assistant)
                throw new ResultException("this account is not an assistant account", (int)HttpStatusCode.BadRequest);

            return assistant;
        }

        private async Task<UserEntity> CreateAssistantUserAsync(AssistantAssignment request, Guid callerUserGuid)
        {
            var fullName = (request.FullName ?? string.Empty).Trim();
            var phoneNumber = (request.PhoneNumber ?? string.Empty).Trim();
            var password = request.Password ?? string.Empty;

            if (fullName.Length == 0)
                throw new ResultException("send the assistant name, or the id of an existing assistant account", (int)HttpStatusCode.BadRequest);

            if (phoneNumber.Length == 0)
                throw new ResultException("the assistant phone number is required", (int)HttpStatusCode.BadRequest);

            if (password.Length < MinAssistantPasswordLength)
                throw new ResultException($"the assistant password must be at least {MinAssistantPasswordLength} characters", (int)HttpStatusCode.BadRequest);

            var existing = await _userRepo.FirstOrDefaultAsync(
                new CleanArchitecture.Core.Entites.Users.Specefication.ReadByPhoneSpecification(phoneNumber));

            if (existing != null)
                throw new ResultException("this phone number already has an account, assign it by its id", (int)HttpStatusCode.BadRequest);

            var user = new UserEntity(
                fullName,
                phoneNumber,
                BCrypt.Net.BCrypt.HashPassword(password),
                UserRole.Assistant,
                null,
                Trim(request.Email),
                callerUserGuid);

            return await _userRepo.AddAsync(user);
        }

        private async Task EnsureRoomNameIsFreeAsync(int centerId, string name, int? roomId)
        {
            var rooms = await _roomRepo.ListAsync(
                new CleanArchitecture.Core.Entites.Centers.Specification.ReadRoomsByCenterIdSpecification(centerId));

            var clash = rooms.Any(r => r.Id != roomId && string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));

            if (clash)
                throw new ResultException("a room with this name already exists in this center", (int)HttpStatusCode.BadRequest);
        }

        private static void EnsureCreator(Guid creator, Guid caller, string message)
        {
            if (creator != caller)
                throw new ResultException(message, (int)HttpStatusCode.Forbidden);
        }

        private static string RequireName(string? name)
        {
            var trimmed = (name ?? string.Empty).Trim();

            if (trimmed.Length == 0)
                throw new ResultException("the name is required", (int)HttpStatusCode.BadRequest);

            return trimmed;
        }

        private static string? Trim(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static CenterResult Map(CenterEntity center)
        {
            return new CenterResult
            {
                CenterId = center._CenterId,
                Name = center.Name,
                Address = center.Address,
                PhoneNumber = center.PhoneNumber,
                RoomsCount = center.Rooms?.Count ?? 0
            };
        }

        private static RoomResult Map(RoomEntity room)
        {
            return new RoomResult
            {
                RoomId = room._RoomId,
                CenterId = room.Center?._CenterId ?? Guid.Empty,
                CenterName = room.Center?.Name ?? string.Empty,
                Name = room.Name,
                Capacity = room.Capacity
            };
        }

        private static AssistantResult Map(TeacherAssistantEntity link)
        {
            return new AssistantResult
            {
                TeacherAssistantId = link._TeacherAssistantId,
                AssistantUserId = link.AssistantUser?._UserId ?? Guid.Empty,
                FullName = link.AssistantUser?.FullName ?? string.Empty,
                PhoneNumber = link.AssistantUser?.PhoneNumber ?? string.Empty,
                Email = link.AssistantUser?.Email,
                IsActive = link.IsActive,
                AddedAt = link.CreatedOn
            };
        }
    }
}
