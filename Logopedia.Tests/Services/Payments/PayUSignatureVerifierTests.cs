using Microsoft.Extensions.Options;
using Logopedia.Infrastructure.Services.Payments;

namespace Logopedia.Tests.Services.Payments;

public class PayUSignatureVerifierTests
{
    // Reference hash computed externally:
    //   printf '%s' '{"test":1}secret' | md5sum  →  28a001862950ac954886e5615d06f025
    private const string Body = "{\"test\":1}";
    private const string SecondKey = "secret";
    private const string ValidHash = "28a001862950ac954886e5615d06f025";

    private static PayUSignatureVerifier CreateSut(string secondKey = SecondKey)
    {
        var opts = Options.Create(new PayUOptions { SecondKey = secondKey });
        return new PayUSignatureVerifier(opts);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForValidMd5Signature()
    {
        var sut = CreateSut();
        var header = $"sender=checkout;signature={ValidHash};algorithm=MD5;content=DOCUMENT";

        Assert.True(sut.Verify(Body, header));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenBodyTampered()
    {
        var sut = CreateSut();
        var header = $"signature={ValidHash};algorithm=MD5";

        Assert.False(sut.Verify("{\"test\":2}", header));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenAlgorithmNotMd5()
    {
        var sut = CreateSut();
        var header = $"signature={ValidHash};algorithm=SHA256";

        Assert.False(sut.Verify(Body, header));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenHeaderMissing()
    {
        var sut = CreateSut();

        Assert.False(sut.Verify(Body, null));
        Assert.False(sut.Verify(Body, ""));
        Assert.False(sut.Verify(Body, "   "));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenSecondKeyEmpty()
    {
        var sut = CreateSut(secondKey: "");
        var header = $"signature={ValidHash};algorithm=MD5";

        Assert.False(sut.Verify(Body, header));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenBodyEmpty()
    {
        var sut = CreateSut();
        var header = $"signature={ValidHash};algorithm=MD5";

        Assert.False(sut.Verify("", header));
    }

    [Fact]
    public void Verify_ParsesHeaderInArbitraryOrder()
    {
        var sut = CreateSut();
        var headerA = $"algorithm=MD5;signature={ValidHash}";
        var headerB = $"signature={ValidHash};algorithm=MD5;sender=checkout";

        Assert.True(sut.Verify(Body, headerA));
        Assert.True(sut.Verify(Body, headerB));
    }

    [Fact]
    public void Verify_AcceptsUppercaseSignature()
    {
        var sut = CreateSut();
        var header = $"signature={ValidHash.ToUpperInvariant()};algorithm=MD5";

        Assert.True(sut.Verify(Body, header));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenSignaturePartMissing()
    {
        var sut = CreateSut();

        Assert.False(sut.Verify(Body, "algorithm=MD5"));
        Assert.False(sut.Verify(Body, "sender=checkout;algorithm=MD5"));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenSignatureMalformed()
    {
        var sut = CreateSut();
        // truncated hash — different length, FixedTimeEquals branch must reject before comparison
        var header = "signature=abc;algorithm=MD5";

        Assert.False(sut.Verify(Body, header));
    }
}
