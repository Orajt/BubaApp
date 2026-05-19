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

public class OrderServicePagedTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"orders-paged-{Guid.NewGuid()}")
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

    private static async Task<ApplicationUser> SeedUserAsync(ApplicationDbContext db, string id, string email)
    {
        var user = new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Order> SeedOrderAsync(
        ApplicationDbContext db,
        string userId,
        OrderStatus status = OrderStatus.Pending,
        DateTime? createdAt = null,
        string? payuOrderId = null)
    {
        var order = new Order
        {
            UserId = userId,
            Status = status,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            PayUOrderId = payuOrderId
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    [Fact]
    public async Task GetPagedAsync_returns_orders_sorted_by_createdat_desc()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedUserAsync(db, "u1", "u1@example.com");
        await SeedOrderAsync(db, "u1", createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        await SeedOrderAsync(db, "u1", createdAt: new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        await SeedOrderAsync(db, "u1", createdAt: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        var sut = CreateService(options);

        var result = await sut.GetPagedAsync(1, 10, null, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.TotalCount);
        Assert.NotNull(result.Value);
        Assert.True(result.Value![0].CreatedAt > result.Value[1].CreatedAt);
        Assert.True(result.Value[1].CreatedAt > result.Value[2].CreatedAt);
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_email_substring_case_insensitive()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedUserAsync(db, "u1", "alice@a.com");
        await SeedUserAsync(db, "u2", "bob@b.com");
        await SeedUserAsync(db, "u3", "Alicja@c.com");
        await SeedOrderAsync(db, "u1");
        await SeedOrderAsync(db, "u2");
        await SeedOrderAsync(db, "u3");
        var sut = CreateService(options);

        var result = await sut.GetPagedAsync(1, 10, "ali", null);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.TotalCount);
        Assert.NotNull(result.Value);
        Assert.All(result.Value!, o => Assert.Contains("ali", o.User.Email!, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_status()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedUserAsync(db, "u1", "u1@example.com");
        await SeedOrderAsync(db, "u1", status: OrderStatus.Pending);
        await SeedOrderAsync(db, "u1", status: OrderStatus.Completed);
        await SeedOrderAsync(db, "u1", status: OrderStatus.Cancelled);
        var sut = CreateService(options);

        var result = await sut.GetPagedAsync(1, 10, null, OrderStatus.Completed);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        var only = Assert.Single(result.Value!);
        Assert.Equal(OrderStatus.Completed, only.Status);
    }

    [Fact]
    public async Task GetPagedAsync_combines_email_and_status_filters()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedUserAsync(db, "alice", "alice@a.com");
        await SeedUserAsync(db, "bob", "bob@b.com");
        await SeedOrderAsync(db, "alice", status: OrderStatus.Pending);
        await SeedOrderAsync(db, "alice", status: OrderStatus.Completed);
        await SeedOrderAsync(db, "bob", status: OrderStatus.Pending);
        await SeedOrderAsync(db, "bob", status: OrderStatus.Completed);
        var sut = CreateService(options);

        var result = await sut.GetPagedAsync(1, 10, "alice", OrderStatus.Pending);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task GetPagedAsync_paginates_results()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        await SeedUserAsync(db, "u1", "u1@example.com");
        for (var i = 0; i < 25; i++)
        {
            await SeedOrderAsync(db, "u1", createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(i));
        }
        var sut = CreateService(options);

        var result = await sut.GetPagedAsync(2, 10, null, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.NotNull(result.Value);
        Assert.Equal(10, result.Value!.Count);
    }

    [Fact]
    public async Task GetPagedAsync_returns_validation_failure_when_page_less_than_one()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var result = await sut.GetPagedAsync(0, 10, null, null);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task GetPagedAsync_returns_validation_failure_when_pagesize_out_of_range()
    {
        var (db, options) = CreateDb();
        await using var _ = db;
        var sut = CreateService(options);

        var tooSmall = await sut.GetPagedAsync(1, 0, null, null);
        var tooLarge = await sut.GetPagedAsync(1, 101, null, null);

        Assert.True(tooSmall.IsFailure);
        Assert.Equal(ErrorType.Validation, tooSmall.ErrorType);
        Assert.True(tooLarge.IsFailure);
        Assert.Equal(ErrorType.Validation, tooLarge.ErrorType);
    }
}
