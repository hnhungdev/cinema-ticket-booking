namespace CinemaTicketBooking.Application.Abstractions.Otp;

public interface IOtpService
{
    Task<string> GenerateAndStoreOtpAsync(
        string email,
        OtpTypeEnum type,
        object? userData);

    Task<OtpResult<T>> VerifyOtpAsync<T>(
        string email,
        string otpCode,
        OtpTypeEnum type);

    Task<OtpCacheItem?> GetOtpDataAsync(
        string email,
        OtpTypeEnum type);

    Task RemoveOtpAsync(
        string email,
        OtpTypeEnum type);
}

public enum OtpTypeEnum
{
    Register = 1,
    ResetPassword = 2
}

public sealed class OtpCacheItem
{
    public string Email { get; set; } = string.Empty;

    public string OtpCode { get; set; } = string.Empty;

    public OtpTypeEnum Type { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public int AttemptCount { get; set; }

    public int MaxAttempts { get; set; }

    public string? UserDataJson { get; set; }
}

public sealed class OtpResult<T>
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public int RemainingAttempts { get; set; }

    public T? UserData { get; set; }
}