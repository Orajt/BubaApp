using Logopedia.Tests.Helpers;
using Logopedia.Infrastructure.RateLimiting;

namespace Logopedia.Tests.Infrastructure.RateLimiting;

public sealed class RateLimiterGateTests
{
    private static RateLimitingOptions BuildOptions(bool enabled = true, int permitLimit = 2)
        => new()
        {
            Enabled = enabled,
            Comments = new RateLimitPolicyOptions
            {
                PermitLimit = permitLimit,
                WindowSeconds = 60,
                QueueLimit = 0,
                SegmentsPerWindow = 6
            }
        };

    [Fact]
    public async Task AcquireAsync_AllowsRequests_UpToPermitLimit()
    {
        using var gate = new RateLimiterGate(new TestOptionsMonitor<RateLimitingOptions>(BuildOptions()));

        var first = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");
        var second = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");

        Assert.True(first.Allowed);
        Assert.True(second.Allowed);
    }

    [Fact]
    public async Task AcquireAsync_BlocksRequest_WhenLimitExceeded()
    {
        using var gate = new RateLimiterGate(new TestOptionsMonitor<RateLimitingOptions>(BuildOptions()));

        await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");
        await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");
        var third = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");

        Assert.False(third.Allowed);
        Assert.NotNull(third.RetryAfter);
        Assert.True(third.RetryAfter <= TimeSpan.FromSeconds(60));
    }

    [Fact]
    public async Task AcquireAsync_PartitionsAreIndependent()
    {
        using var gate = new RateLimiterGate(new TestOptionsMonitor<RateLimitingOptions>(BuildOptions()));

        var u1a = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");
        var u1b = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");
        var u2a = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u2");
        var u2b = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u2");

        Assert.True(u1a.Allowed);
        Assert.True(u1b.Allowed);
        Assert.True(u2a.Allowed);
        Assert.True(u2b.Allowed);
    }

    [Fact]
    public async Task AcquireAsync_AlwaysAllows_WhenDisabledInOptions()
    {
        using var gate = new RateLimiterGate(new TestOptionsMonitor<RateLimitingOptions>(BuildOptions(enabled: false)));

        for (int i = 0; i < 10; i++)
        {
            var result = await gate.AcquireAsync(RateLimiterPolicies.Comments, "user:u1");
            Assert.True(result.Allowed);
            Assert.Null(result.RetryAfter);
        }
    }
}
