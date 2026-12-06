namespace BookingSimulator.Api.Domain;

/// <summary>
/// Lỗi nghiệp vụ mang mã lỗi ổn định. Adapter HTTP map mã sang status tương ứng.
/// </summary>
public sealed class DomainRuleException : Exception
{
    public DomainRuleException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public string ErrorCode { get; }
}
