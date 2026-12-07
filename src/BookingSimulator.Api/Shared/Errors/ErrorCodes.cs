namespace BookingSimulator.Api.Shared.Errors;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string HotelOpsUnreachable = "HOTELOPS_UNREACHABLE";
    public const string HotelOpsRejected = "HOTELOPS_REJECTED";
    public const string HotelOpsResultUnknown = "HOTELOPS_RESULT_UNKNOWN";
    public const string InternalError = "INTERNAL_ERROR";
}
