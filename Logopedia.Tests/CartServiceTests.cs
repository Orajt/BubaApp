using Logopedia.Core.Common;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Logopedia.Tests;

public class CartServiceTests
{
    private static Product MakeProduct(int id, string name = "Konspekt", decimal price = 49.99m, bool isActive = true)
        => new()
        {
            Id = id,
            Name = name,
            Price = price,
            IsActive = isActive,
            CategoryId = 1,
            Category = new ProductCategory
            {
                Id = 1,
                Name = "Taktyka",
                Icon = "soccer",
                ColorGradient = "linear-gradient(135deg, #1A2030, #8CC800)"
            }
        };

    private static CartService CreateService(string? cookieValue, Mock<IProductService> productMock)
    {
        var requestCookies = new Mock<IRequestCookieCollection>();
        if (cookieValue != null)
        {
            var val = cookieValue;
            requestCookies.Setup(c => c.TryGetValue(CartCookieDefaults.CartCookieName, out val)).Returns(true);
        }
        else
        {
            string? noVal = null;
            requestCookies.Setup(c => c.TryGetValue(CartCookieDefaults.CartCookieName, out noVal)).Returns(false);
        }

        var request = new Mock<HttpRequest>();
        request.Setup(r => r.Cookies).Returns(requestCookies.Object);

        var httpContext = new Mock<HttpContext>();
        httpContext.Setup(c => c.Request).Returns(request.Object);

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(httpContext.Object);

        return new CartService(accessor.Object, productMock.Object);
    }

    private static CartService CreateServiceWithNullContext(Mock<IProductService> productMock)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        return new CartService(accessor.Object, productMock.Object);
    }

    // GetItemsAsync

    [Fact]
    public async Task GetItemsAsync_ReturnsEmptyList_WhenNoCookie()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateService(null, productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
        productMock.Verify(s => s.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetItemsAsync_ReturnsEmptyList_WhenNoHttpContext()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateServiceWithNullContext(productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task GetItemsAsync_ReturnsEmptyList_WhenCookieValueIsEmpty()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateService("", productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task GetItemsAsync_ReturnsMappedItems_ForValidIds()
    {
        var productMock = new Mock<IProductService>();
        productMock.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(Result<Product?>.Success(MakeProduct(1, "Konspekt A", 39.99m)));
        productMock.Setup(s => s.GetByIdAsync(2)).ReturnsAsync(Result<Product?>.Success(MakeProduct(2, "Konspekt B", 59.99m)));
        var service = CreateService("1,2", productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Equal("Konspekt A", result.Value[0].Name);
        Assert.Equal(39.99m, result.Value[0].Price);
        Assert.Equal("Taktyka", result.Value[0].CategoryName);
    }

    [Fact]
    public async Task GetItemsAsync_SkipsInactiveProducts()
    {
        var productMock = new Mock<IProductService>();
        productMock.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(Result<Product?>.Success(MakeProduct(1, isActive: false)));
        productMock.Setup(s => s.GetByIdAsync(2)).ReturnsAsync(Result<Product?>.Success(MakeProduct(2)));
        var service = CreateService("1,2", productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal(2, result.Value![0].ProductId);
    }

    [Fact]
    public async Task GetItemsAsync_SkipsNotFoundProducts()
    {
        var productMock = new Mock<IProductService>();
        productMock.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(Result<Product?>.Failure(ErrorType.NotFound, "Nie znaleziono"));
        productMock.Setup(s => s.GetByIdAsync(2)).ReturnsAsync(Result<Product?>.Success(MakeProduct(2)));
        var service = CreateService("1,2", productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal(2, result.Value![0].ProductId);
    }

    [Fact]
    public async Task GetItemsAsync_DeduplicatesCookieIds()
    {
        var productMock = new Mock<IProductService>();
        productMock.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(Result<Product?>.Success(MakeProduct(1)));
        productMock.Setup(s => s.GetByIdAsync(2)).ReturnsAsync(Result<Product?>.Success(MakeProduct(2)));
        var service = CreateService("1,1,2,1", productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        productMock.Verify(s => s.GetByIdAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetItemsAsync_IgnoresNonIntCookieSegments()
    {
        var productMock = new Mock<IProductService>();
        productMock.Setup(s => s.GetByIdAsync(2)).ReturnsAsync(Result<Product?>.Success(MakeProduct(2)));
        var service = CreateService("abc,2,xyz", productMock);

        var result = await service.GetItemsAsync();

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal(2, result.Value![0].ProductId);
    }

    // GetCountAsync

    [Fact]
    public async Task GetCountAsync_ReturnsZero_WhenNoHttpContext()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateServiceWithNullContext(productMock);

        var count = await service.GetCountAsync();

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task GetCountAsync_ReturnsZero_WhenNoCookie()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateService(null, productMock);

        var count = await service.GetCountAsync();

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task GetCountAsync_ReturnsDedupedCount_WithoutHittingDb()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateService("3,3,7,abc,7", productMock);

        var count = await service.GetCountAsync();

        Assert.Equal(2, count);
        productMock.Verify(s => s.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    // GetTotal

    [Fact]
    public void GetTotal_SumsAllItemPrices()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateService(null, productMock);
        var items = new List<CartItem>
        {
            new(1, "A", 39.99m, "Kat", "icon", "grad"),
            new(2, "B", 59.99m, "Kat", "icon", "grad"),
            new(3, "C", 10.00m, "Kat", "icon", "grad"),
        };

        var total = service.GetTotal(items);

        Assert.Equal(109.98m, total);
    }

    [Fact]
    public void GetTotal_ReturnsZero_ForEmptyList()
    {
        var productMock = new Mock<IProductService>();
        var service = CreateService(null, productMock);

        var total = service.GetTotal([]);

        Assert.Equal(0m, total);
    }
}
