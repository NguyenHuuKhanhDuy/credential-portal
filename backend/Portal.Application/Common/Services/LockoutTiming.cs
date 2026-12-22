namespace Portal.Application.Common.Services;

/// <summary>Time left on an account lockout. Each caller keeps its own rounding of the result.</summary>
public static class LockoutTiming
{
    public static TimeSpan Remaining(DateTimeOffset? lockoutEnd, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return (lockoutEnd ?? now) - now;
    }
}
