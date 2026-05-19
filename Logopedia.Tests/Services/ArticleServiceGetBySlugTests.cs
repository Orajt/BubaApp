using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests.Services;

public class ArticleServiceGetBySlugTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    [Fact]
    public async Task GetBySlugAsync_DefaultMode_ReturnsPublishedArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article
        {
            Title = "Opublikowany",
            Slug = "opublikowany",
            Content = "Treść",
            IsPublished = true,
            PublishedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetBySlugAsync("opublikowany");

        Assert.NotNull(result);
        Assert.Equal("Opublikowany", result!.Title);
    }

    [Fact]
    public async Task GetBySlugAsync_DefaultMode_ReturnsNullForUnpublishedArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article
        {
            Title = "Szkic",
            Slug = "szkic",
            Content = "Treść",
            IsPublished = false,
        });
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetBySlugAsync("szkic");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetBySlugAsync_PreviewMode_ReturnsUnpublishedArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article
        {
            Title = "Szkic",
            Slug = "szkic",
            Content = "Treść",
            IsPublished = false,
        });
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetBySlugAsync("szkic", includeUnpublished: true);

        Assert.NotNull(result);
        Assert.Equal("Szkic", result!.Title);
        Assert.False(result.IsPublished);
    }

    [Fact]
    public async Task GetBySlugAsync_PreviewMode_StillReturnsPublishedArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article
        {
            Title = "Opublikowany",
            Slug = "opublikowany",
            Content = "Treść",
            IsPublished = true,
            PublishedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetBySlugAsync("opublikowany", includeUnpublished: true);

        Assert.NotNull(result);
        Assert.Equal("Opublikowany", result!.Title);
    }

    [Fact]
    public async Task GetBySlugAsync_DefaultMode_ReturnsNullForMissingSlug()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetBySlugAsync("nieistnieje");

        Assert.Null(result);
    }
}
