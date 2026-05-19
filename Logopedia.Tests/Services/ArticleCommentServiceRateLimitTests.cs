using Logopedia.Tests.Helpers;
using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests.Services;

public sealed class ArticleCommentServiceRateLimitTests
{
    private static async Task<(ArticleCommentService Service, ApplicationDbContext Db)> CreateAsync(
        FakeRateLimiterGate gate)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(options);
        db.Articles.Add(new Article { Id = 1, Title = "Test", Slug = "test", IsPublished = true, Content = "" });
        db.Users.Add(new ApplicationUser { Id = "user-A", UserName = "user-a", Email = "user-a@test.com" });
        await db.SaveChangesAsync();

        var factory = new TestDbContextFactory(options);
        return (new ArticleCommentService(factory, gate), db);
    }

    [Fact]
    public async Task CreateAsync_ReturnsRateLimited_WhenGateBlocks()
    {
        var gate = new FakeRateLimiterGate(allowed: false, retryAfter: TimeSpan.FromSeconds(15));
        var (svc, db) = await CreateAsync(gate);
        await using var _ = db;

        var result = await svc.CreateAsync(
            new CreateArticleCommentInput { ArticleId = 1, Content = "Hello" },
            "user-A");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.RateLimited, result.ErrorType);
        Assert.Contains("15 s", result.ErrorMessage);
        Assert.Equal(0, await db.ArticleComments.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_Succeeds_WhenGateAllows()
    {
        var gate = new FakeRateLimiterGate(allowed: true);
        var (svc, db) = await CreateAsync(gate);
        await using var _ = db;

        var result = await svc.CreateAsync(
            new CreateArticleCommentInput { ArticleId = 1, Content = "Hello" },
            "user-A");

        Assert.True(result.IsSuccess);
        Assert.Equal("Hello", result.Value!.Content);
        Assert.Equal(1, await db.ArticleComments.CountAsync());
    }
}
