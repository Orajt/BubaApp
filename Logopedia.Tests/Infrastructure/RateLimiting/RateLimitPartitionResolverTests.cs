using System.Net;
using System.Security.Claims;
using Logopedia.Infrastructure.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace Logopedia.Tests.Infrastructure.RateLimiting;

public sealed class RateLimitPartitionResolverTests
{
    private static readonly RateLimitPolicyOptions DefaultPolicy = new()
    {
        PermitLimit = 10,
        WindowSeconds = 60,
        QueueLimit = 0,
        SegmentsPerWindow = 6
    };

    [Fact]
    public void Resolve_ReturnsNoLimiter_WhenUserIsAdmin()
    {
        var resolver = new RateLimitPartitionResolver();
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Role, "Admin") },
                authenticationType: "TestAuth"))
        };

        var partition = resolver.Resolve(http, DefaultPolicy);

        Assert.Equal("admin", partition.PartitionKey);
    }

    [Fact]
    public void Resolve_ReturnsUserPartition_WhenAuthenticated()
    {
        var resolver = new RateLimitPartitionResolver();
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "abc-123") },
                authenticationType: "TestAuth"))
        };

        var partition = resolver.Resolve(http, DefaultPolicy);

        Assert.Equal("user:abc-123", partition.PartitionKey);
    }

    [Fact]
    public void Resolve_ReturnsIpPartition_WhenAnonymous()
    {
        var resolver = new RateLimitPartitionResolver();
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("1.2.3.4");

        var partition = resolver.Resolve(http, DefaultPolicy);

        Assert.Equal("ip:1.2.3.4", partition.PartitionKey);
    }

    [Fact]
    public void Resolve_ReturnsIpUnknown_WhenRemoteIpNull()
    {
        var resolver = new RateLimitPartitionResolver();
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = null;

        var partition = resolver.Resolve(http, DefaultPolicy);

        Assert.Equal("ip:unknown", partition.PartitionKey);
    }
}
