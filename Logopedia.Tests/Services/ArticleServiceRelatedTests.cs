using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests.Services;

public class ArticleServiceRelatedTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static Article MakeArticle(int id, int? categoryId, bool isPublished = true, bool isFeatured = false, int viewCount = 0) =>
        new Article
        {
            Id = id,
            Title = $"Article {id}",
            Slug = $"article-{id}",
            PublishedAt = DateTime.UtcNow,
            ArticleCategoryId = categoryId,
            IsPublished = isPublished,
            IsFeatured = isFeatured,
            ViewCount = viewCount
        };

    [Fact]
    public async Task GetRelatedAsync_ReturnEmptyList_WhenCategoryIdIsNull()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(MakeArticle(1, categoryId: null));
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetRelatedAsync(excludeId: 99, categoryId: null);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRelatedAsync_ExcludesCurrentArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.AddRange(
            MakeArticle(1, categoryId: 10),
            MakeArticle(2, categoryId: 10)
        );
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetRelatedAsync(excludeId: 1, categoryId: 10);

        Assert.DoesNotContain(result, a => a.Id == 1);
        Assert.Single(result);
    }

    [Fact]
    public async Task GetRelatedAsync_ReturnsFeaturedBeforeNonFeatured()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.AddRange(
            MakeArticle(1, categoryId: 10, isFeatured: false),
            MakeArticle(2, categoryId: 10, isFeatured: true),
            MakeArticle(3, categoryId: 10, isFeatured: false)
        );
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetRelatedAsync(excludeId: 99, categoryId: 10);

        Assert.Equal(2, result[0].Id);
        Assert.True(result[0].IsFeatured);
        Assert.All(result.Skip(1), a => Assert.False(a.IsFeatured));
    }

    [Fact]
    public async Task GetRelatedAsync_SortsByViewCountDescWhenFeaturedEqual()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.AddRange(
            MakeArticle(1, categoryId: 10, isFeatured: false, viewCount: 5),
            MakeArticle(2, categoryId: 10, isFeatured: false, viewCount: 20),
            MakeArticle(3, categoryId: 10, isFeatured: false, viewCount: 10)
        );
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetRelatedAsync(excludeId: 99, categoryId: 10);

        Assert.Equal([2, 3, 1], result.Select(a => a.Id).ToList());
    }

    [Fact]
    public async Task GetRelatedAsync_LimitsResultsToCount()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.AddRange(Enumerable.Range(1, 10).Select(i => MakeArticle(i, categoryId: 10)));
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetRelatedAsync(excludeId: 99, categoryId: 10, count: 4);

        Assert.Equal(4, result.Count);
    }

    [Fact]
    public async Task GetRelatedAsync_ExcludesUnpublishedArticles()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.AddRange(
            MakeArticle(1, categoryId: 10, isPublished: true),
            MakeArticle(2, categoryId: 10, isPublished: false),
            MakeArticle(3, categoryId: 10, isPublished: true)
        );
        await db.SaveChangesAsync();
        var service = new ArticleService(new TestDbContextFactory(options));

        var result = await service.GetRelatedAsync(excludeId: 99, categoryId: 10);

        Assert.All(result, a => Assert.True(a.IsPublished));
        Assert.Equal(2, result.Count);
    }
}
