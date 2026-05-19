using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Logopedia.Tests;

public class CartCookieWriterTests
{
    private static (CartCookieWriter Writer, Mock<IResponseCookies> ResponseCookies) CreateWriter(string? existingCookie = null)
    {
        var cookieVal = existingCookie;
        var requestCookies = new Mock<IRequestCookieCollection>();
        requestCookies
            .Setup(c => c.TryGetValue(CartCookieDefaults.CartCookieName, out cookieVal))
            .Returns(existingCookie is not null);

        var request = new Mock<HttpRequest>();
        request.Setup(r => r.Cookies).Returns(requestCookies.Object);

        var responseCookies = new Mock<IResponseCookies>();
        var response = new Mock<HttpResponse>();
        response.Setup(r => r.Cookies).Returns(responseCookies.Object);

        var httpContext = new Mock<HttpContext>();
        httpContext.Setup(c => c.Request).Returns(request.Object);
        httpContext.Setup(c => c.Response).Returns(response.Object);

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(httpContext.Object);

        return (new CartCookieWriter(accessor.Object), responseCookies);
    }

    // Add

    [Fact]
    public void Add_AppendsCookieWithNewItem_WhenCartIsEmpty()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: null);

        writer.Add(5);

        responseCookies.Verify(c => c.Append(
            CartCookieDefaults.CartCookieName,
            "5",
            It.IsAny<CookieOptions>()), Times.Once);
    }

    [Fact]
    public void Add_AppendsItemToExistingCookie()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: "1,2");

        writer.Add(3);

        responseCookies.Verify(c => c.Append(
            CartCookieDefaults.CartCookieName,
            "1,2,3",
            It.IsAny<CookieOptions>()), Times.Once);
    }

    [Fact]
    public void Add_DoesNotWriteCookie_WhenItemAlreadyExists()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: "1,2,3");

        writer.Add(2);

        responseCookies.Verify(c => c.Append(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CookieOptions>()), Times.Never);
    }

    [Fact]
    public void Add_DoesNotWriteCookie_WhenMaxItemsReached()
    {
        var fullCookie = string.Join(',', Enumerable.Range(1, CartCookieDefaults.MaxItems));
        var (writer, responseCookies) = CreateWriter(existingCookie: fullCookie);

        writer.Add(999);

        responseCookies.Verify(c => c.Append(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CookieOptions>()), Times.Never);
    }

    [Fact]
    public void Add_WritesCookieWithSecureHttpOnlyOptions()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: null);
        CookieOptions? capturedOptions = null;
        responseCookies
            .Setup(c => c.Append(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CookieOptions>()))
            .Callback<string, string, CookieOptions>((_, _, opts) => capturedOptions = opts);

        writer.Add(1);

        Assert.NotNull(capturedOptions);
        Assert.True(capturedOptions.HttpOnly);
        Assert.True(capturedOptions.Secure);
        Assert.Equal(SameSiteMode.Lax, capturedOptions.SameSite);
        Assert.Equal(TimeSpan.FromDays(CartCookieDefaults.CookieMaxAgeDays), capturedOptions.MaxAge);
        Assert.Equal("/", capturedOptions.Path);
    }

    // Remove

    [Fact]
    public void Remove_UpdatesCookie_WhenItemExistsInCart()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: "1,2,3");

        writer.Remove(2);

        responseCookies.Verify(c => c.Append(
            CartCookieDefaults.CartCookieName,
            "1,3",
            It.IsAny<CookieOptions>()), Times.Once);
    }

    [Fact]
    public void Remove_DeletesCookie_WhenLastItemRemoved()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: "5");

        writer.Remove(5);

        responseCookies.Verify(c => c.Delete(CartCookieDefaults.CartCookieName), Times.Once);
        responseCookies.Verify(c => c.Append(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CookieOptions>()), Times.Never);
    }

    [Fact]
    public void Remove_DoesNothing_WhenItemNotInCart()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: "1,2");

        writer.Remove(99);

        responseCookies.Verify(c => c.Append(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CookieOptions>()), Times.Never);
        responseCookies.Verify(c => c.Delete(It.IsAny<string>()), Times.Never);
    }

    // Clear

    [Fact]
    public void Clear_DeletesCookie()
    {
        var (writer, responseCookies) = CreateWriter(existingCookie: "1,2,3");

        writer.Clear();

        responseCookies.Verify(c => c.Delete(CartCookieDefaults.CartCookieName), Times.Once);
    }
}
