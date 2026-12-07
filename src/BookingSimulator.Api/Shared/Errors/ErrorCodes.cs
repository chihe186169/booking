namespace BookingSimulator.Api.Shared.Errors;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string GuestIdRequired = "GUEST_ID_REQUIRED";
    public const string RoomRateNotConfigured = "ROOM_RATE_NOT_CONFIGURED";
    public const string InvalidDateRange = "INVALID_DATE_RANGE";
    public const string GuestCountExceedsCapacity = "GUEST_COUNT_EXCEEDS_CAPACITY";
    public const string BookingOverlap = "BOOKING_OVERLAP";
    public const string BookingNotFound = "BOOKING_NOT_FOUND";
    public const string BookingStatusInvalid = "BOOKING_STATUS_INVALID";
    public const string RoomNotFound = "ROOM_NOT_FOUND";
    public const string RoomNotReady = "ROOM_NOT_READY";
    public const string RoomBlocked = "ROOM_BLOCKED";
    public const string ReadyConditionNotMet = "READY_CONDITION_NOT_MET";
    public const string StaleTurnover = "STALE_TURNOVER";
    public const string DuplicateEvent = "DUPLICATE_EVENT";
    public const string DeliveryStateInvalid = "DELIVERY_STATE_INVALID";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string HotelOpsUnreachable = "HOTELOPS_UNREACHABLE";
    public const string HotelOpsRejected = "HOTELOPS_REJECTED";
    public const string HotelOpsOperationUnresolved = "HOTELOPS_OPERATION_UNRESOLVED";
    public const string ResetConfirmationRequired = "RESET_CONFIRMATION_REQUIRED";
    public const string CheckInDateInvalid = "CHECK_IN_DATE_INVALID";
    public const string RoomStateConflict = "ROOM_STATE_CONFLICT";
    public const string StaleEvent = "STALE_EVENT";
    public const string ResetNotAllowed = "RESET_NOT_ALLOWED";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string InternalError = "INTERNAL_ERROR";
}
