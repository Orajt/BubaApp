using System.ComponentModel.DataAnnotations;
using Logopedia.Infrastructure.RateLimiting;
using Microsoft.Extensions.Configuration;

namespace Logopedia.Tests.Infrastructure.RateLimiting;

public sealed class RateLimitingOptionsTests
{
    [Fact]
    public void Bind_FromInMemoryConfiguration_ReadsValues()
    {
        var data = new Dictionary<string, string?>
        {
            ["RateLimiting:Enabled"] = "true",
            ["RateLimiting:Global:PermitLimit"] = "42",
            ["RateLimiting:Global:WindowSeconds"] = "30",
            ["RateLimiting:Global:SegmentsPerWindow"] = "6",
            ["RateLimiting:Global:QueueLimit"] = "0"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(data)
            .Build();

        var options = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>();

        Assert.NotNull(options);
        Assert.True(options!.Enabled);
        Assert.Equal(42, options.Global.PermitLimit);
        Assert.Equal(TimeSpan.FromSeconds(30), options.Global.Window);
    }

    [Fact]
    public void Options_ValidationFails_WhenPermitLimitZero()
    {
        var policy = new RateLimitPolicyOptions { PermitLimit = 0, WindowSeconds = 60, SegmentsPerWindow = 6 };
        var results = new List<ValidationResult>();
        var context = new ValidationContext(policy);

        var isValid = Validator.TryValidateObject(policy, context, results, validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(RateLimitPolicyOptions.PermitLimit)));
    }
}
