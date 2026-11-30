using System.Security.Cryptography;
using System.Text.Json;
using CinemaTicketBooking.Application.Abstractions.Otp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace CinemaTicketBooking.Infrastructure.Otp;

public sealed class OtpService : IOtpService
{
    private readonly ILogger<OtpService> _logger;
    private readonly IDatabase _redis;
    private readonly OtpOptions _otpOptions;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public OtpService(
        IConnectionMultiplexer redis,
        ILogger<OtpService> logger,
        IOptions<OtpOptions> otpOptions)
    {
        _redis = redis.GetDatabase();
        _logger = logger;
        _otpOptions = otpOptions.Value;
    }

    public async Task<string> GenerateAndStoreOtpAsync(
        string email,
        OtpTypeEnum type,
        object? userData)
    {
        var rateLimitCheck = await CheckRateLimitAsync(email, type);

        if (!rateLimitCheck.IsAllowed)
            throw new InvalidOperationException(rateLimitCheck.Reason);

        var otp = GenerateSecureOtp(_otpOptions.Length);

        var now = DateTimeOffset.UtcNow;

        var item = new OtpCacheItem
        {
            Email = email,
            OtpCode = otp,
            Type = type,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(_otpOptions.ExpirationMinutes),
            AttemptCount = 0,
            MaxAttempts = _otpOptions.MaxAttempts,
            UserDataJson = userData is null ? null : JsonSerializer.Serialize(userData)
        };

        var key = GetOtpKey(email, type);

        var json = JsonSerializer.Serialize(item, JsonOptions);

        await _redis.StringSetAsync(
            key,
            json,
            TimeSpan.FromMinutes(_otpOptions.ExpirationMinutes));

        _logger.LogInformation(
            "Generated OTP for {email} type {Type}",
            email,
            type);

        return otp;
    }

    public async Task<OtpResult<T>> VerifyOtpAsync<T>(
        string email,
        string otpCode,
        OtpTypeEnum type)
    {
        var key = GetOtpKey(email, type);

        var lockKey = $"{key}:lock";

        var lockTaken = await _redis.LockTakeAsync(
            lockKey,
            "lock",
            TimeSpan.FromSeconds(5));

        if (!lockTaken)
        {
            return new OtpResult<T>
            {
                Success = false,
                Message = "OTP verification busy."
            };
        }

        try
        {
            var cacheItem = await GetOtpDataAsync(email, type);

            if (cacheItem is null)
            {
                return new OtpResult<T>
                {
                    Success = false,
                    Message = "OTP expired or not found."
                };
            }

            cacheItem.AttemptCount++;

            if (cacheItem.AttemptCount >= cacheItem.MaxAttempts)
            {
                await RemoveOtpAsync(email, type);

                return new OtpResult<T>
                {
                    Success = false,
                    Message = "Max attempts exceeded."
                };
            }

            if (!cacheItem.OtpCode.Equals(
                    otpCode,
                    StringComparison.Ordinal))
            {
                await SaveOtpAsync(cacheItem);

                return new OtpResult<T>
                {
                    Success = false,
                    Message = "Invalid OTP.",
                    RemainingAttempts =
                        cacheItem.MaxAttempts -
                        cacheItem.AttemptCount
                };
            }

            await SaveOtpAsync(cacheItem);

            T? userData = default;

            if (!string.IsNullOrWhiteSpace(
                    cacheItem.UserDataJson))
            {
                userData = JsonSerializer.Deserialize<T>(
                    cacheItem.UserDataJson);
            }

            return new OtpResult<T>
            {
                Success = true,
                Message = "OTP verified.",
                UserData = userData
            };
        }
        finally
        {
            await _redis.LockReleaseAsync(
                lockKey,
                "lock");
        }
    }

    public async Task<OtpCacheItem?> GetOtpDataAsync(
        string email,
        OtpTypeEnum type)
    {
        var key = GetOtpKey(email, type);

        var json = await _redis.StringGetAsync(key);

        if (json.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<OtpCacheItem>(
            json!,
            JsonOptions);
    }

    public async Task RemoveOtpAsync(
        string email,
        OtpTypeEnum type)
    {
        await _redis.KeyDeleteAsync(GetOtpKey(email, type));
    }

    private async Task SaveOtpAsync(OtpCacheItem item)
    {
        var key = GetOtpKey(item.Email, item.Type);

        var ttl = item.ExpiresAt - DateTimeOffset.UtcNow;

        if (ttl <= TimeSpan.Zero)
        {
            await _redis.KeyDeleteAsync(key);
            return;
        }

        var json = JsonSerializer.Serialize(item, JsonOptions);

        await _redis.StringSetAsync(
            key,
            json,
            ttl);
    }

    private static string GenerateSecureOtp(int length)
    {
        Span<char> chars = stackalloc char[length];

        for (var i = 0; i < length; i++)
        {
            chars[i] =
                (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        return new string(chars);
    }

    private static string GetOtpKey(
        string email,
        OtpTypeEnum type)
    {
        return $"otp:{(int)type}:{email.ToLowerInvariant()}";
    }

    #region RateLimit

    private async Task<(bool IsAllowed, string Reason)> CheckRateLimitAsync(
        string email,
        OtpTypeEnum type)
    {
        var key = $"otp:ratelimit:{(int)type}:{email}";

        var count = await _redis.StringIncrementAsync(key);

        if (count == 1)
        {
            await _redis.KeyExpireAsync(
                key,
                TimeSpan.FromMinutes(5));
        }

        if (count > 5)
        {
            return (false, "Too many OTP requests.");
        }

        return (true, string.Empty);
    }

    #endregion
}