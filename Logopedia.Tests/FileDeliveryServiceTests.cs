using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests;

public class FileDeliveryServiceTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static FileDeliveryService CreateService(DbContextOptions<ApplicationDbContext> options)
        => new FileDeliveryService(new TestDbContextFactory(options));

    private static async Task<(Order Order, Product Product, OrderItem Item)> SeedOrderWithItemAsync(
        ApplicationDbContext db, int orderId = 1)
    {
        var category = new ProductCategory { Name = "Taktyka", Icon = "icon", ColorGradient = "grad" };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();

        var product = new Product
        {
            Name = $"Konspekt {orderId}",
            Description = "Opis",
            Price = 49.99m,
            IsActive = true,
            CategoryId = category.Id
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var order = new Order
        {
            UserId = "user-1",
            Status = OrderStatus.Completed,
            CreatedAt = DateTime.UtcNow
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var item = new OrderItem
        {
            OrderId = order.Id,
            ProductId = product.Id,
            UnitPrice = product.Price,
            Quantity = 1
        };
        db.OrderItems.Add(item);
        await db.SaveChangesAsync();

        return (order, product, item);
    }

    private static async Task<FileAccessToken> SeedTokenAsync(ApplicationDbContext db, int orderItemId)
    {
        var token = new FileAccessToken
        {
            OrderItemId = orderItemId,
            Token = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };
        db.FileAccessTokens.Add(token);
        await db.SaveChangesAsync();
        return token;
    }

    // --- GetTokensForOrderAsync ---

    [Fact]
    public async Task GetTokensForOrderAsync_NoTokensExist_ReturnsSuccessWithEmptyList()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var (order, _, _) = await SeedOrderWithItemAsync(db);
        var sut = CreateService(options);

        var result = await sut.GetTokensForOrderAsync(order.Id);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task GetTokensForOrderAsync_OrderDoesNotExist_ReturnsSuccessWithEmptyList()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.GetTokensForOrderAsync(999);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task GetTokensForOrderAsync_TokenExists_ReturnsTokenWithProduct()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var (order, product, item) = await SeedOrderWithItemAsync(db);
        var seeded = await SeedTokenAsync(db, item.Id);
        var sut = CreateService(options);

        var result = await sut.GetTokensForOrderAsync(order.Id);

        Assert.True(result.IsSuccess);
        var token = Assert.Single(result.Value!);
        Assert.Equal(seeded.Token, token.Token);
        Assert.NotNull(token.OrderItem);
        Assert.NotNull(token.OrderItem.Product);
        Assert.Equal(product.Name, token.OrderItem.Product.Name);
    }

    [Fact]
    public async Task GetTokensForOrderAsync_MultipleItemsWithTokens_ReturnsAllTokens()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var (order, _, item1) = await SeedOrderWithItemAsync(db);

        var category = db.ProductCategories.First();
        var product2 = new Product { Name = "Konspekt 2", Description = "Opis", Price = 29.99m, IsActive = true, CategoryId = category.Id };
        db.Products.Add(product2);
        await db.SaveChangesAsync();
        var item2 = new OrderItem { OrderId = order.Id, ProductId = product2.Id, UnitPrice = 29.99m, Quantity = 1 };
        db.OrderItems.Add(item2);
        await db.SaveChangesAsync();

        await SeedTokenAsync(db, item1.Id);
        await SeedTokenAsync(db, item2.Id);
        var sut = CreateService(options);

        var result = await sut.GetTokensForOrderAsync(order.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
    }

    [Fact]
    public async Task GetTokensForOrderAsync_DoesNotReturnTokensFromOtherOrders()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var (order1, _, item1) = await SeedOrderWithItemAsync(db, orderId: 1);
        var (order2, _, item2) = await SeedOrderWithItemAsync(db, orderId: 2);

        await SeedTokenAsync(db, item1.Id);
        await SeedTokenAsync(db, item2.Id);
        var sut = CreateService(options);

        var result = await sut.GetTokensForOrderAsync(order1.Id);

        Assert.True(result.IsSuccess);
        var token = Assert.Single(result.Value!);
        Assert.Equal(item1.Id, token.OrderItemId);
    }
}
