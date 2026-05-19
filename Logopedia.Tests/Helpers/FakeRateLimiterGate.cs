using Logopedia.Infrastructure.RateLimiting;

namespace Logopedia.Tests.Helpers;

public sealed class FakeRateLimiterGate : IRateLimiterGate
{
    private readonly RateLimiterGateResult _result;

    public FakeRateLimiterGate(bool allowed = true, TimeSpan? retryAfter = null)
    {
        _result = new RateLimiterGateResult(allowed, retryAfter);
    }

    public ValueTask<RateLimiterGateResult> AcquireAsync(
        string policyName,
        string partitionKey,
        CancellationToken ct = default)
        => ValueTask.FromResult(_result);
}
