using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Infrastructure.Services.Email;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Logopedia.Tests;

public class OrderServiceTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static OrderService CreateService(
        DbContextOptions<ApplicationDbContext> options,
        Mock<ICartService>? cartMock = null,
        Mock<IFileDeliveryService>? fileDeliveryMock = null,
        Mock<IEmailService>? emailServiceMock = null)
    {
        cartMock ??= new Mock<ICartService>();
        fileDeliveryMock ??= DefaultFileDeliveryMock();
        emailServiceMock ??= DefaultEmailServiceMock();
        return new OrderService(
            new TestDbContextFactory(options),
            cartMock.Object,
            fileDeliveryMock.Object,
            emailServiceMock.Object,
            NullLogger<OrderService>.Instance);
    }

    private static Mock<IEmailService> DefaultEmailServiceMock()
    {
        var mock = new Mock<IEmailService>();
        mock.Setup(s => s.QueueOrderCompletionAsync(It.IsAny<int>()))
            .ReturnsAsync(Result.Success());
        return mock;
    }

    private static Mock<IFileDeliveryService> DefaultFileDeliveryMock()
    {
        var mock = new Mock<IFileDeliveryService>();
        mock.Setup(s => s.GenerateTokensForOrderAsync(It.IsAny<int>()))
            .ReturnsAsync(Result.Success());
        return mock;
    }

    private static Mock<ICartService> CartWithItems(params (int id, decimal price)[] items)
    {
        var mock = new Mock<ICartService>();
        var cartItems = items
            .Select(i => new CartItem(i.id, $"Produkt {i.id}", i.price, "Kategoria", "icon", "gradient"))
            .ToList();
        mock.Setup(c => c.GetItemsAsync()).ReturnsAsync(Result<List<CartItem>>.Success(cartItems));
        return mock;
    }

    private static Mock<ICartService> EmptyCart()
    {
        var mock = new Mock<ICartService>();
        mock.Setup(c => c.GetItemsAsync()).ReturnsAsync(Result<List<CartItem>>.Success([]));
        return mock;
    }

    private static async Task<Product> SeedProductAsync(ApplicationDbContext db, int id, decimal price = 49.99m)
    {
        var category = new ProductCategory { Name = "Taktyka", Icon = "icon", ColorGradient = "grad" };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();

        var product = new Product
        {
            Id = id,
            Name = $"Konspekt {id}",
            Description = "Opis",
            Price = price,
            IsActive = true,
            CategoryId = category.Id
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    private static async Task<Order> SeedOrderAsync(ApplicationDbContext db, string userId = "user-1", string? payuOrderId = null)
    {
        var order = new Order
        {
            UserId = userId,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            PayUOrderId = payuOrderId
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    // --- CreateFromCartAsync ---

    [Fact]
    public async Task CreateFromCartAsync_EmptyUserId_ReturnsUnauthorized()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options, EmptyCart());

        var result = await sut.CreateFromCartAsync("");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }

    [Fact]
    public async Task CreateFromCartAsync_WhitespaceUserId_ReturnsUnauthorized()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options, EmptyCart());

        var result = await sut.CreateFromCartAsync("   ");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }

    [Fact]
    public async Task CreateFromCartAsync_EmptyCart_ReturnsValidationFailure()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options, EmptyCart());

        var result = await sut.CreateFromCartAsync("user-1");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task CreateFromCartAsync_CartWithNoActiveProducts_ReturnsValidationFailure()
    {
        var (db, options) = CreateDb();
        await using var _ = db;

        var inactiveProduct = new Product
        {
            Id = 99,
            Name = "Inactive",
            Description = "Opis",
            Price = 10m,
            IsActive = false,
            CategoryId = 1
        };
        db.Products.Add(inactiveProduct);
        await db.SaveChangesAsync();

        var sut = CreateService(options, CartWithItems((99, 10m)));

        var result = await sut.CreateFromCartAsync("user-1");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task CreateFromCartAsync_ValidCart_CreatesOrderWithPendingStatus()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedProductAsync(db, id: 1, price: 49.99m);

        var sut = CreateService(options, CartWithItems((1, 49.99m)));

        var result = await sut.CreateFromCartAsync("user-1");

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Pending, result.Value!.Status);
        Assert.Equal("user-1", result.Value.UserId);
    }

    [Fact]
    public async Task CreateFromCartAsync_ValidCart_MapsUnitPriceFromProduct()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedProductAsync(db, id: 1, price: 79.00m);

        var sut = CreateService(options, CartWithItems((1, 50.00m)));

        var result = await sut.CreateFromCartAsync("user-1");

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value!.OrderItems);
        Assert.Equal(79.00m, item.UnitPrice);
    }

    [Fact]
    public async Task CreateFromCartAsync_ValidCart_PersistsOrderToDatabase()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedProductAsync(db, id: 1, price: 49.99m);

        var sut = CreateService(options, CartWithItems((1, 49.99m)));
        var result = await sut.CreateFromCartAsync("user-1");

        await using var verifyDb = new ApplicationDbContext(options);
        var persisted = await verifyDb.Orders.Include(o => o.OrderItems).FirstOrDefaultAsync(o => o.Id == result.Value!.Id);
        Assert.NotNull(persisted);
        Assert.Single(persisted.OrderItems);
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNotFound()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.GetByIdAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsOrder()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var order = await SeedOrderAsync(db, userId: "user-42");
        var sut = CreateService(options);

        var result = await sut.GetByIdAsync(order.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(order.Id, result.Value!.Id);
        Assert.Equal("user-42", result.Value.UserId);
    }

    // --- SetExternalPaymentIdAsync ---

    [Fact]
    public async Task SetExternalPaymentIdAsync_EmptyPaymentId_ReturnsValidationFailure()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.SetExternalPaymentIdAsync(1, "");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task SetExternalPaymentIdAsync_NonExistingOrder_ReturnsNotFound()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.SetExternalPaymentIdAsync(999, "MOCK-abc");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task SetExternalPaymentIdAsync_ValidInput_PersistsPaymentId()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var order = await SeedOrderAsync(db);
        var sut = CreateService(options);

        var result = await sut.SetExternalPaymentIdAsync(order.Id, "MOCK-xyz");

        Assert.True(result.IsSuccess);
        await using var verifyDb = new ApplicationDbContext(options);
        var updated = await verifyDb.Orders.FindAsync(order.Id);
        Assert.Equal("MOCK-xyz", updated!.PayUOrderId);
    }

    // --- MarkCompletedAsync ---

    [Fact]
    public async Task MarkCompletedAsync_EmptyPaymentId_ReturnsValidationFailure()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.MarkCompletedAsync("");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task MarkCompletedAsync_UnknownPaymentId_ReturnsNotFound()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.MarkCompletedAsync("MOCK-unknown");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task MarkCompletedAsync_KnownPaymentId_SetsStatusCompleted()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var order = await SeedOrderAsync(db, payuOrderId: "MOCK-abc");
        var sut = CreateService(options);

        var result = await sut.MarkCompletedAsync("MOCK-abc");

        Assert.True(result.IsSuccess);
        await using var verifyDb = new ApplicationDbContext(options);
        var updated = await verifyDb.Orders.FindAsync(order.Id);
        Assert.Equal(OrderStatus.Completed, updated!.Status);
    }

    [Fact]
    public async Task MarkCompletedAsync_KnownPaymentId_CallsGenerateTokensForOrder()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var order = await SeedOrderAsync(db, payuOrderId: "MOCK-abc");
        var fileDeliveryMock = DefaultFileDeliveryMock();
        var sut = CreateService(options, fileDeliveryMock: fileDeliveryMock);

        await sut.MarkCompletedAsync("MOCK-abc");

        fileDeliveryMock.Verify(s => s.GenerateTokensForOrderAsync(order.Id), Times.Once);
    }

    [Fact]
    public async Task MarkCompletedAsync_TokenGenerationFails_StillReturnsSuccess()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedOrderAsync(db, payuOrderId: "MOCK-fail");
        var fileDeliveryMock = new Mock<IFileDeliveryService>();
        fileDeliveryMock.Setup(s => s.GenerateTokensForOrderAsync(It.IsAny<int>()))
            .ReturnsAsync(Result.Failure(ErrorType.Unexpected, "Storage error"));
        var sut = CreateService(options, fileDeliveryMock: fileDeliveryMock);

        var result = await sut.MarkCompletedAsync("MOCK-fail");

        Assert.True(result.IsSuccess);
    }

    // --- MarkCancelledAsync ---

    [Fact]
    public async Task MarkCancelledAsync_EmptyPaymentId_ReturnsValidationFailure()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.MarkCancelledAsync("   ");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task MarkCancelledAsync_UnknownPaymentId_ReturnsNotFound()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.MarkCancelledAsync("MOCK-unknown");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task MarkCancelledAsync_KnownPaymentId_SetsStatusCancelled()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var order = await SeedOrderAsync(db, payuOrderId: "MOCK-def");
        var sut = CreateService(options);

        var result = await sut.MarkCancelledAsync("MOCK-def");

        Assert.True(result.IsSuccess);
        await using var verifyDb = new ApplicationDbContext(options);
        var updated = await verifyDb.Orders.FindAsync(order.Id);
        Assert.Equal(OrderStatus.Cancelled, updated!.Status);
    }
}
