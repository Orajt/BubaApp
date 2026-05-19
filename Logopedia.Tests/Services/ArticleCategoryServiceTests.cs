using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests.Services;

public class ArticleCategoryServiceTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static async Task<ArticleCategory> SeedCategoryAsync(ApplicationDbContext db, string name = "Taktyka")
    {
        var category = new ArticleCategory { Name = name };
        db.ArticleCategories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    private static async Task SeedArticleForCategoryAsync(ApplicationDbContext db, int categoryId)
    {
        db.Articles.Add(new Article
        {
            Title = "Artykuł testowy",
            Slug = "artykul-testowy",
            PublishedAt = DateTime.UtcNow,
            ArticleCategoryId = categoryId
        });
        await db.SaveChangesAsync();
    }

    // GetAllAsync

    [Fact]
    public async Task GetAllAsync_ReturnsAllCategories()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        await SeedCategoryAsync(db, "Taktyka");
        await SeedCategoryAsync(db, "Motoryka");
        var service = new ArticleCategoryService(new TestDbContextFactory(options));

        var result = await service.GetAllAsync();

        Assert.Equal(2, result.Count);
    }

    // CreateAsync

    [Fact]
    public async Task CreateAsync_PersistsCategory_WhenNameIsUnique()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new ArticleCategoryService(new TestDbContextFactory(options));

        var result = await service.CreateAsync("Motoryka");

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await db.ArticleCategories.CountAsync());
        var saved = await db.ArticleCategories.FirstAsync();
        Assert.Equal("Motoryka", saved.Name);
    }

    [Fact]
    public async Task CreateAsync_ReturnsConflict_WhenNameIsDuplicate()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        await SeedCategoryAsync(db, "Taktyka");
        var service = new ArticleCategoryService(new TestDbContextFactory(options));

        var result = await service.CreateAsync("TAKTYKA");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("już istnieje", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    // UpdateAsync

    [Fact]
    public async Task UpdateAsync_ReturnsConflict_WhenNameCollidesWithOtherCategory()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        await SeedCategoryAsync(db, "Taktyka");
        var second = await SeedCategoryAsync(db, "Motoryka");
        var service = new ArticleCategoryService(new TestDbContextFactory(options));

        var result = await service.UpdateAsync(second.Id, "TAKTYKA");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    // DeleteAsync

    [Fact]
    public async Task DeleteAsync_DeletesCategory_WhenNoArticlesAssigned()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        var service = new ArticleCategoryService(new TestDbContextFactory(options));

        var result = await service.DeleteAsync(category.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, await db.ArticleCategories.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsConflict_WhenArticleAssigned()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        await SeedArticleForCategoryAsync(db, category.Id);
        var service = new ArticleCategoryService(new TestDbContextFactory(options));

        var result = await service.DeleteAsync(category.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("przypisana", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, await db.ArticleCategories.CountAsync());
    }
}
