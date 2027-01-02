namespace BookingSimulator.Api.Shared.Errors;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string RoomsNotSynced = "ROOMS_NOT_SYNCED";
    public const string SyncPending = "SYNC_PENDING";
    public const string SyncRequestNotFound = "SYNC_REQUEST_NOT_FOUND";
    public const string SyncResultConflict = "SYNC_RESULT_CONFLICT";
    public const string SyncKeyRejected = "SYNC_KEY_REJECTED";
    public const string SyncNotConfigured = "SYNC_NOT_CONFIGURED";
    public const string InternalError = "INTERNAL_ERROR";
}
