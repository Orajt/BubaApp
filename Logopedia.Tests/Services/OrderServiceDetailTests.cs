using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Infrastructure.Services.Email;
using Logopedia.Tests.Helpers;

namespace Logopedia.Tests.Services;

public class OrderServiceDetailTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"orders-detail-{Guid.NewGuid()}")
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static OrderService CreateService(DbContextOptions<ApplicationDbContext> options)
    {
        var cartMock = new Mock<ICartService>();
        var fileDeliveryMock = new Mock<IFileDeliveryService>();
        var emailServiceMock = new Mock<IEmailService>();
        return new OrderService(
            new TestDbContextFactory(options),
            cartMock.Object,
            fileDeliveryMock.Object,
            emailServiceMock.Object,
            NullLogger<OrderService>.Instance);
    }

    private static async Task<ProductCategory> SeedCategoryAsync(ApplicationDbContext db)
    {
        var category = new ProductCategory { Name = "Taktyka", Icon = "icon", ColorGradient = "grad" };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    private static async Task<Product> SeedProductAsync(ApplicationDbContext db, int categoryId, string name, decimal price)
    {
        var product = new Product
        {
            Name = name,
            Description = "Opis",
            Price = price,
            IsActive = true,
            CategoryId = categoryId
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    [Fact]
    public async Task GetByIdWithDetailsAsync_returns_order_with_user_items_products_and_tokens()
    {
        var (db, options) = CreateDb();
        await using var _ = db;

        var user = new ApplicationUser { Id = "u1", UserName = "buyer@example.com", Email = "buyer@example.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var category = await SeedCategoryAsync(db);
        var p1 = await SeedProductAsync(db, category.Id, "Konspekt A", 49.99m);
        var p2 = await SeedProductAsync(db, category.Id, "Konspekt B", 59.99m);

        var order = new Order
        {
            UserId = "u1",
            Status = OrderStatus.Completed,
            CreatedAt = DateTime.UtcNow,
            OrderItems = new List<OrderItem>
            {
                new() { ProductId = p1.Id, UnitPrice = p1.Price, Quantity = 1 },
                new() { ProductId = p2.Id, UnitPrice = p2.Price, Quantity = 2 }
            }
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var token = new FileAccessToken
        {
            Id = Guid.NewGuid(),
            OrderItemId = order.OrderItems.First().Id,
            Token = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };
        db.FileAccessTokens.Add(token);
        await db.SaveChangesAsync();

        var sut = CreateService(options);

        var result = await sut.GetByIdWithDetailsAsync(order.Id);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotNull(result.Value!.User);
        Assert.Equal("buyer@example.com", result.Value.User.Email);
        Assert.Equal(2, result.Value.OrderItems.Count);
        Assert.All(result.Value.OrderItems, item => Assert.NotNull(item.Product));
        Assert.Single(result.Value.OrderItems, item => item.FileAccessToken is not null);
    }

    [Fact]
    public async Task GetByIdWithDetailsAsync_returns_not_found_for_missing_order()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.GetByIdWithDetailsAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Contains("999", result.ErrorMessage);
    }

    [Fact]
    public async Task GetByIdWithDetailsAsync_returns_order_without_token_when_none_generated()
    {
        var (db, options) = CreateDb();
        await using var _ = db;

        var user = new ApplicationUser { Id = "u1", UserName = "buyer@example.com", Email = "buyer@example.com" };
        db.Users.Add(user);
        var category = await SeedCategoryAsync(db);
        var product = await SeedProductAsync(db, category.Id, "Konspekt", 49.99m);
        var order = new Order
        {
            UserId = "u1",
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            OrderItems = new List<OrderItem>
            {
                new() { ProductId = product.Id, UnitPrice = product.Price, Quantity = 1 }
            }
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var sut = CreateService(options);

        var result = await sut.GetByIdWithDetailsAsync(order.Id);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        var item = Assert.Single(result.Value!.OrderItems);
        Assert.Null(item.FileAccessToken);
    }
}
