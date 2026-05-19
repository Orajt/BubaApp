using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Logopedia.Infrastructure.Extensions;
using Logopedia.Infrastructure.Services.Payments;

namespace Logopedia.Tests.Services.Payments;

public class AddLogopediaPaymentsTests
{
    private static IServiceCollection CreateBaseServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        return services;
    }

    private static IConfiguration BuildConfig(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    [Fact]
    public void Provider_Mock_RegistersMockPaymentService()
    {
        var services = CreateBaseServices();
        var config = BuildConfig(new Dictionary<string, string?> { ["Payments:Provider"] = "Mock" });

        services.AddLogopediaPayments(config);

        using var sp = services.BuildServiceProvider();
        var paymentService = sp.GetRequiredService<IPaymentService>();

        Assert.IsType<MockPaymentService>(paymentService);
    }

    [Fact]
    public void Provider_PayU_RegistersPayUPaymentService()
    {
        var services = CreateBaseServices();
        var config = BuildConfig(new Dictionary<string, string?>
        {
            ["Payments:Provider"] = "PayU",
            ["PayU:BaseUrl"] = "https://secure.snd.payu.com",
            ["PayU:ClientId"] = "abc",
            ["PayU:ClientSecret"] = "def",
            ["PayU:MerchantPosId"] = "12345",
            ["PayU:SecondKey"] = "key"
        });

        services.AddLogopediaPayments(config);

        using var sp = services.BuildServiceProvider();
        var paymentService = sp.GetRequiredService<IPaymentService>();

        Assert.IsType<PayUPaymentService>(paymentService);
    }

    [Fact]
    public void Provider_Unknown_Throws()
    {
        var services = CreateBaseServices();
        var config = BuildConfig(new Dictionary<string, string?> { ["Payments:Provider"] = "Stripe" });

        Assert.Throws<InvalidOperationException>(() => services.AddLogopediaPayments(config));
    }

    [Fact]
    public void Provider_Missing_DefaultsToMock()
    {
        var services = CreateBaseServices();
        var config = BuildConfig(new Dictionary<string, string?>());

        services.AddLogopediaPayments(config);

        using var sp = services.BuildServiceProvider();
        var paymentService = sp.GetRequiredService<IPaymentService>();

        Assert.IsType<MockPaymentService>(paymentService);
    }

    [Fact]
    public void SignatureVerifier_AlwaysRegistered()
    {
        var services = CreateBaseServices();
        var config = BuildConfig(new Dictionary<string, string?> { ["Payments:Provider"] = "Mock" });

        services.AddLogopediaPayments(config);

        using var sp = services.BuildServiceProvider();
        var verifier = sp.GetRequiredService<IPayUSignatureVerifier>();

        Assert.IsType<PayUSignatureVerifier>(verifier);
    }

    [Fact]
    public void ProviderCaseInsensitive_PayU_LowerCase_RegistersPayUPaymentService()
    {
        var services = CreateBaseServices();
        var config = BuildConfig(new Dictionary<string, string?>
        {
            ["Payments:Provider"] = "payu",
            ["PayU:BaseUrl"] = "https://secure.snd.payu.com"
        });

        services.AddLogopediaPayments(config);

        using var sp = services.BuildServiceProvider();
        var paymentService = sp.GetRequiredService<IPaymentService>();

        Assert.IsType<PayUPaymentService>(paymentService);
    }
}
