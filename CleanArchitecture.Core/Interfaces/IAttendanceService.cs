namespace CleanArchitecture.Core.Interfaces
{
    public interface IAttendanceService<TRequest,TResponse>
    {
        public ValueTask<TResponse> ScanBarcodeAsync(TRequest request);
        public ValueTask<TResponse> CloseSessionAndMarkAbsentAsync(Guid sessionId, Guid closedByUserId);
        public ValueTask<List<CleanArchitecture.Core.Entites.OfflineSession.AttendanceSessionSummary>> ReadSessionsAsync(Guid callerUserGuid, string? status, int take);
        public ValueTask<CleanArchitecture.Core.Entites.AttendanceRecord.Results.AttendanceLog> ReadLogAsync(Guid callerUserGuid, string? date, int take);
        public ValueTask<CleanArchitecture.Core.Entites.OfflineSession.AttendanceSessionSummary> OpenSessionAsync(Guid callerUserGuid, Guid courseId, string? date, string? title, int? centerId, int? roomId);
    }
}
