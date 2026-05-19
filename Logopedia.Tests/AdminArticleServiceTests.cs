using Logopedia.Core.Common;
using Logopedia.Core.Models;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Logopedia.Tests;

public class AdminArticleServiceTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static Mock<IArticleAssetService> CreateAssetMock()
    {
        var mock = new Mock<IArticleAssetService>();
        mock.Setup(s => s.GenerateCoverThumbnailsAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync((int _, string url) =>
                string.IsNullOrEmpty(url)
                    ? Result<(string sm, string md)>.Success((string.Empty, string.Empty))
                    : Result<(string sm, string md)>.Success((url, url)));
        mock.Setup(s => s.ArchiveCoverAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync(Result<string>.Success(string.Empty));
        mock.Setup(s => s.PromoteDraftInlineAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync((Guid _, int _, string html) => Result<string>.Success(html ?? string.Empty));
        mock.Setup(s => s.DeleteArticleFolderAsync(It.IsAny<int>()))
            .ReturnsAsync(Result.Success());
        return mock;
    }

    private static AdminArticleService CreateService(
        DbContextOptions<ApplicationDbContext> options,
        Mock<IArticleAssetService>? assetMock = null,
        Mock<IHtmlSanitizationService>? sanitizerMock = null)
    {
        var slugService = new Mock<ISlugService>();
        slugService.Setup(s => s.Generate(It.IsAny<string>()))
            .Returns<string>(t => t.ToLower().Replace(" ", "-"));

        assetMock ??= CreateAssetMock();

        sanitizerMock ??= new Mock<IHtmlSanitizationService>();
        sanitizerMock
            .Setup(s => s.Sanitize(It.IsAny<string?>()))
            .Returns<string?>(html => html ?? string.Empty);

        return new AdminArticleService(
            new TestDbContextFactory(options),
            slugService.Object,
            sanitizerMock.Object,
            assetMock.Object,
            NullLogger<AdminArticleService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_PersistsAllNewFields()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var model = new CreateArticleModel
        {
            Title = "Test Article",
            Content = "Treść artykułu",
            CoverImageUrl = "/img/cover.jpg",
            IsPublished = true,
            IsFeatured = false,
            Excerpt = "Krótka zajawka artykułu",
            Icon = "Icons.Material.Filled.SportsSoccer",
            ColorGradient = "linear-gradient(135deg, #1A2030, #2E3D5C)",
        };

        var result = await service.CreateAsync(model);

        Assert.True(result.IsSuccess);
        var saved = await db.Articles.AsNoTracking().FirstAsync();
        Assert.Equal("Krótka zajawka artykułu", saved.Excerpt);
        Assert.Equal("Icons.Material.Filled.SportsSoccer", saved.Icon);
        Assert.Equal("linear-gradient(135deg, #1A2030, #2E3D5C)", saved.ColorGradient);
        Assert.Equal(model.CoverImageUrl, saved.ThumbnailSmUrl);
        Assert.Equal(model.CoverImageUrl, saved.ThumbnailMdUrl);
    }

    [Fact]
    public async Task CreateAsync_NullableFieldsAreNull_WhenNotProvided()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var model = new CreateArticleModel
        {
            Title = "Minimal",
            Content = "Treść",
            CoverImageUrl = "/img/test.jpg",
        };

        var result = await service.CreateAsync(model);

        Assert.True(result.IsSuccess);
        var saved = await db.Articles.AsNoTracking().FirstAsync();
        Assert.Null(saved.Excerpt);
        Assert.Null(saved.Icon);
        Assert.Null(saved.ColorGradient);
    }

    [Fact]
    public async Task Update_PersistsAllNewFields()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var existing = new Article
        {
            Title = "Old Title",
            Slug = "old-title",
            Content = "Old content",
            CoverImageUrl = "/img/cover.jpg",
        };
        db.Articles.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateArticleModel
        {
            Title = "New Title",
            Content = "New content",
            CoverImageUrl = "/img/new-cover.jpg",
            Excerpt = "Nowa zajawka",
            Icon = "Icons.Material.Filled.Flag",
            ColorGradient = "linear-gradient(135deg, #8CC800, #1A2030)",
        };

        var result = await service.Update(existing.Id, model);

        Assert.True(result.IsSuccess);
        var updated = await db.Articles.AsNoTracking().FirstAsync();
        Assert.Equal("Nowa zajawka", updated.Excerpt);
        Assert.Equal("Icons.Material.Filled.Flag", updated.Icon);
        Assert.Equal("linear-gradient(135deg, #8CC800, #1A2030)", updated.ColorGradient);
        Assert.Equal(model.CoverImageUrl, updated.ThumbnailSmUrl);
        Assert.Equal(model.CoverImageUrl, updated.ThumbnailMdUrl);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenArticleDoesNotExist()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var model = new CreateArticleModel { Title = "X", Content = "X" };

        var result = await service.Update(999, model);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Update_ClearsNewFields_WhenSetToNull()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var existing = new Article
        {
            Title = "Article",
            Slug = "article",
            Content = "Content",
            CoverImageUrl = "/img/cover.jpg",
            Excerpt = "Stara zajawka",
            Icon = "Icons.Material.Filled.SportsSoccer",
            ColorGradient = "linear-gradient(135deg, #1A2030, #2E3D5C)",
            ThumbnailSmUrl = "/thumbnails/sm.webp",
            ThumbnailMdUrl = "/thumbnails/md.webp",
        };
        db.Articles.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateArticleModel
        {
            Title = "Article",
            Content = "Content",
            CoverImageUrl = "/img/cover.jpg",
        };

        var result = await service.Update(existing.Id, model);

        Assert.True(result.IsSuccess);
        var updated = await db.Articles.AsNoTracking().FirstAsync();
        Assert.Null(updated.Excerpt);
        Assert.Null(updated.Icon);
        Assert.Null(updated.ColorGradient);
    }

    [Fact]
    public async Task CreateAsync_CallsGenerateCoverThumbnails_WithArticleIdAndCoverUrl()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var model = new CreateArticleModel
        {
            Title = "Art",
            Content = "Treść",
            CoverImageUrl = "/img/cover.jpg",
        };

        await service.CreateAsync(model);

        var saved = await db.Articles.AsNoTracking().FirstAsync();
        assetMock.Verify(s => s.GenerateCoverThumbnailsAsync(saved.Id, "/img/cover.jpg"), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_CallsPromoteDraftInline_WithDraftSessionIdAndArticleId()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var draftSession = Guid.NewGuid();
        var model = new CreateArticleModel
        {
            Title = "Art",
            Content = "<p>Treść</p>",
            CoverImageUrl = "/img/cover.jpg",
            DraftSessionId = draftSession,
        };

        await service.CreateAsync(model);

        var saved = await db.Articles.AsNoTracking().FirstAsync();
        assetMock.Verify(s => s.PromoteDraftInlineAsync(draftSession, saved.Id, "<p>Treść</p>"), Times.Once);
    }

    [Fact]
    public async Task Update_CallsGenerateCoverThumbnails_WhenCoverUrlChanges()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var existing = new Article
        {
            Title = "Art", Slug = "art", Content = "C", CoverImageUrl = "/img/c.jpg",
        };
        db.Articles.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateArticleModel
        {
            Title = "Art", Content = "C", CoverImageUrl = "/img/new-cover.jpg",
        };

        await service.Update(existing.Id, model);

        assetMock.Verify(s => s.GenerateCoverThumbnailsAsync(existing.Id, "/img/new-cover.jpg"), Times.Once);
        assetMock.Verify(s => s.ArchiveCoverAsync(existing.Id, "/img/c.jpg"), Times.Once);
    }

    [Fact]
    public async Task Update_DoesNotCallGenerateCoverThumbnails_WhenCoverUrlUnchanged()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var existing = new Article
        {
            Title = "Art", Slug = "art", Content = "C", CoverImageUrl = "/img/c.jpg",
            ThumbnailSmUrl = "/thumbnails/sm.webp",
            ThumbnailMdUrl = "/thumbnails/md.webp",
        };
        db.Articles.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateArticleModel
        {
            Title = "Art", Content = "C", CoverImageUrl = "/img/c.jpg",
        };

        await service.Update(existing.Id, model);

        assetMock.Verify(s => s.GenerateCoverThumbnailsAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        assetMock.Verify(s => s.ArchiveCoverAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RemoveAsync_CallsDeleteArticleFolder()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var article = new Article { Title = "A", Slug = "a", Content = "C", CoverImageUrl = "/img/a.jpg" };
        db.Articles.Add(article);
        await db.SaveChangesAsync();

        var result = await service.RemoveAsync(article.Id);

        Assert.True(result.IsSuccess);
        assetMock.Verify(s => s.DeleteArticleFolderAsync(article.Id), Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_ReturnsSuccess_EvenIfDeleteFolderFails()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        assetMock.Setup(s => s.DeleteArticleFolderAsync(It.IsAny<int>()))
            .ReturnsAsync(Result.Failure(ErrorType.Unexpected, "Disk error"));
        var service = CreateService(options, assetMock);
        var article = new Article { Title = "A", Slug = "a", Content = "C", CoverImageUrl = "/img/a.jpg" };
        db.Articles.Add(article);
        await db.SaveChangesAsync();

        var result = await service.RemoveAsync(article.Id);

        Assert.True(result.IsSuccess);
    }

    // --- GetMainArticleAsync ---

    [Fact]
    public async Task GetMainArticleAsync_ReturnsNull_WhenNoMainExists()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article { Title = "A", Slug = "a", IsMain = false });
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.GetMainArticleAsync();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetMainArticleAsync_ReturnsMainArticle_WhenExists()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article { Title = "Główny", Slug = "glowny", IsMain = true });
        db.Articles.Add(new Article { Title = "Inny", Slug = "inny", IsMain = false });
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.GetMainArticleAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Główny", result.Value!.Title);
    }

    // --- GetFeaturedArticlesAsync ---

    [Fact]
    public async Task GetFeaturedArticlesAsync_ExcludesMainArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article { Title = "Główny", Slug = "g", IsMain = true, IsFeatured = false });
        db.Articles.Add(new Article { Title = "Polecany", Slug = "p", IsMain = false, IsFeatured = true });
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.GetFeaturedArticlesAsync();

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal("Polecany", result.Value![0].Title);
    }

    [Fact]
    public async Task GetFeaturedArticlesAsync_ReturnsEmptyList_WhenNoneFeatured()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article { Title = "A", Slug = "a", IsFeatured = false });
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.GetFeaturedArticlesAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    // --- SetMainArticleAsync ---

    [Fact]
    public async Task SetMainArticleAsync_SetsIsMain_WhenNoCurrentMain()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article { Title = "A", Slug = "a" });
        await db.SaveChangesAsync();
        var id = db.Articles.First().Id;
        var service = CreateService(options);

        var result = await service.SetMainArticleAsync(id);

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var article = await db.Articles.FindAsync(id);
        Assert.True(article!.IsMain);
    }

    [Fact]
    public async Task SetMainArticleAsync_ClearsOldMain_WhenAlreadyExists()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var old = new Article { Title = "Stary główny", Slug = "stary", IsMain = true };
        var newArt = new Article { Title = "Nowy główny", Slug = "nowy", IsMain = false };
        db.Articles.AddRange(old, newArt);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var service = CreateService(options);

        var result = await service.SetMainArticleAsync(newArt.Id);

        Assert.True(result.IsSuccess);
        var oldReloaded = await db.Articles.FindAsync(old.Id);
        var newReloaded = await db.Articles.FindAsync(newArt.Id);
        Assert.False(oldReloaded!.IsMain);
        Assert.True(newReloaded!.IsMain);
    }

    [Fact]
    public async Task SetMainArticleAsync_ClearsFeatured_OnTargetArticle()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var article = new Article { Title = "A", Slug = "a", IsFeatured = true };
        db.Articles.Add(article);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        await service.SetMainArticleAsync(article.Id);

        db.ChangeTracker.Clear();
        var reloaded = await db.Articles.FindAsync(article.Id);
        Assert.False(reloaded!.IsFeatured);
        Assert.True(reloaded.IsMain);
    }

    [Fact]
    public async Task SetMainArticleAsync_ReturnsNotFound_WhenArticleDoesNotExist()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);

        var result = await service.SetMainArticleAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    // --- ClearMainArticleAsync ---

    [Fact]
    public async Task ClearMainArticleAsync_SetsIsMainToFalse()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var article = new Article { Title = "A", Slug = "a", IsMain = true };
        db.Articles.Add(article);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.ClearMainArticleAsync(article.Id);

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var reloaded = await db.Articles.FindAsync(article.Id);
        Assert.False(reloaded!.IsMain);
    }

    [Fact]
    public async Task ClearMainArticleAsync_ReturnsNotFound_WhenArticleDoesNotExist()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);

        var result = await service.ClearMainArticleAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    // --- AddFeaturedArticleAsync ---

    [Fact]
    public async Task AddFeaturedArticleAsync_SetsFeatured_WhenUnderLimit()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var article = new Article { Title = "A", Slug = "a", IsFeatured = false, IsMain = false };
        db.Articles.Add(article);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.AddFeaturedArticleAsync(article.Id);

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var reloaded = await db.Articles.FindAsync(article.Id);
        Assert.True(reloaded!.IsFeatured);
    }

    [Fact]
    public async Task AddFeaturedArticleAsync_ReturnsConflict_WhenLimitReached()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        for (var i = 0; i < 4; i++)
            db.Articles.Add(new Article { Title = $"F{i}", Slug = $"f{i}", IsFeatured = true, IsMain = false });
        var candidate = new Article { Title = "Kandydat", Slug = "kandydat", IsFeatured = false, IsMain = false };
        db.Articles.Add(candidate);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.AddFeaturedArticleAsync(candidate.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task AddFeaturedArticleAsync_ReturnsConflict_WhenArticleIsMain()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var article = new Article { Title = "Główny", Slug = "g", IsMain = true, IsFeatured = false };
        db.Articles.Add(article);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.AddFeaturedArticleAsync(article.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task AddFeaturedArticleAsync_ReturnsNotFound_WhenArticleDoesNotExist()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);

        var result = await service.AddFeaturedArticleAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task AddFeaturedArticleAsync_IgnoresMainArticlesInCount()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        db.Articles.Add(new Article { Title = "Main", Slug = "main", IsMain = true, IsFeatured = false });
        for (var i = 0; i < 4; i++)
            db.Articles.Add(new Article { Title = $"F{i}", Slug = $"f{i}", IsFeatured = true, IsMain = false });
        var candidate = new Article { Title = "Nowy", Slug = "nowy", IsFeatured = false, IsMain = false };
        db.Articles.Add(candidate);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.AddFeaturedArticleAsync(candidate.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    // --- RemoveFeaturedArticleAsync ---

    [Fact]
    public async Task RemoveFeaturedArticleAsync_ClearsFeatured()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var article = new Article { Title = "A", Slug = "a", IsFeatured = true };
        db.Articles.Add(article);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.RemoveFeaturedArticleAsync(article.Id);

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var reloaded = await db.Articles.FindAsync(article.Id);
        Assert.False(reloaded!.IsFeatured);
    }

    [Fact]
    public async Task RemoveFeaturedArticleAsync_ReturnsNotFound_WhenArticleDoesNotExist()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);

        var result = await service.RemoveFeaturedArticleAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    // --- ReplaceFeaturedArticleAsync ---

    [Fact]
    public async Task ReplaceFeaturedArticleAsync_SwapsCorrectly()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var toRemove = new Article { Title = "Usuwany", Slug = "usuwany", IsFeatured = true };
        var toAdd = new Article { Title = "Dodawany", Slug = "dodawany", IsFeatured = false };
        db.Articles.AddRange(toRemove, toAdd);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var service = CreateService(options);

        var result = await service.ReplaceFeaturedArticleAsync(toAdd.Id, toRemove.Id);

        Assert.True(result.IsSuccess);
        var removed = await db.Articles.FindAsync(toRemove.Id);
        var added = await db.Articles.FindAsync(toAdd.Id);
        Assert.False(removed!.IsFeatured);
        Assert.True(added!.IsFeatured);
    }

    [Fact]
    public async Task ReplaceFeaturedArticleAsync_ReturnsConflict_WhenAddingMain()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var mainArticle = new Article { Title = "Główny", Slug = "g", IsMain = true, IsFeatured = false };
        var toRemove = new Article { Title = "Usuwany", Slug = "u", IsFeatured = true };
        db.Articles.AddRange(mainArticle, toRemove);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.ReplaceFeaturedArticleAsync(mainArticle.Id, toRemove.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task ReplaceFeaturedArticleAsync_ReturnsNotFound_WhenToAddMissing()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var toRemove = new Article { Title = "U", Slug = "u", IsFeatured = true };
        db.Articles.Add(toRemove);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.ReplaceFeaturedArticleAsync(999, toRemove.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task ReplaceFeaturedArticleAsync_ReturnsNotFound_WhenToRemoveMissing()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var toAdd = new Article { Title = "D", Slug = "d", IsFeatured = false };
        db.Articles.Add(toAdd);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.ReplaceFeaturedArticleAsync(toAdd.Id, 999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    // --- GetPagedAsync sort order ---

    [Fact]
    public async Task GetPagedAsync_OrdersPublishedArticlesByPublishedAtDescending()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var older = new Article { Title = "Starszy", Slug = "starszy", IsPublished = true, PublishedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        var newer = new Article { Title = "Nowszy", Slug = "nowszy", IsPublished = true, PublishedAt = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc) };
        db.Articles.AddRange(older, newer);
        await db.SaveChangesAsync();
        var service = CreateService(options);

        var result = await service.GetPagedAsync(1, 10);

        Assert.Equal(2, result.Value!.Count);
        Assert.Equal("Nowszy", result.Value![0].Title);
        Assert.Equal("Starszy", result.Value![1].Title);
    }

    [Fact]
    public async Task GetPagedAsync_PlacesDraftsAfterPublished_AndOrdersDraftsByIdDescending()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var published = new Article { Title = "Opublikowany", Slug = "op", IsPublished = true, PublishedAt = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc) };
        db.Articles.Add(published);
        await db.SaveChangesAsync();

        var firstDraft = new Article { Title = "Pierwszy szkic", Slug = "draft-1", IsPublished = false };
        db.Articles.Add(firstDraft);
        await db.SaveChangesAsync();

        var secondDraft = new Article { Title = "Drugi szkic", Slug = "draft-2", IsPublished = false };
        db.Articles.Add(secondDraft);
        await db.SaveChangesAsync();

        var service = CreateService(options);

        var result = await service.GetPagedAsync(1, 10);

        Assert.Equal(3, result.Value!.Count);
        Assert.Equal("Opublikowany", result.Value![0].Title);
        Assert.Equal("Drugi szkic", result.Value![1].Title);
        Assert.Equal("Pierwszy szkic", result.Value![2].Title);
        Assert.True(secondDraft.Id > firstDraft.Id);
    }
}
