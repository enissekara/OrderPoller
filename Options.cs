// Options.cs
namespace OrderPoller;

public sealed record ApiOptions
{
    public string TokenUrl { get; init; } = "";
    public string OrdersUrl { get; init; } = "";
    public string ClientId { get; init; } = "";
    public string ClientSecret { get; init; } = "";
    public string Scope { get; init; } = "";
}

public sealed record PollingOptions
{
    public int IntervalMinutes { get; init; } = 5;
    public int RefreshSkewSeconds { get; init; } = 60;
}
