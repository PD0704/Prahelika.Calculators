namespace Prahelika.Calculators.Api;

/// <summary>How many calculator requests one client may make in a time window. Read from the "RateLimiting" settings.</summary>
public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimiting";

    /// <summary>How many requests one client may make in one window.</summary>
    public int PermitLimit { get; set; } = 60;

    /// <summary>The length of the window, in seconds.</summary>
    public int WindowSeconds { get; set; } = 60;
}