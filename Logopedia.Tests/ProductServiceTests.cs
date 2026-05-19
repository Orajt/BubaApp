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

public class ProductServiceTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static Mock<IProductAssetService> CreateAssetMock()
    {
        var mock = new Mock<IProductAssetService>();
        mock.Setup(s => s.GenerateCoverThumbnailsAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync((int _, string url) =>
                string.IsNullOrEmpty(url)
                    ? Result<(string sm, string md)>.Success((string.Empty, string.Empty))
                    : Result<(string sm, string md)>.Success(($"{url}-480x270", $"{url}-800x450")));
        mock.Setup(s => s.ArchiveCoverAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync(Result<string>.Success(string.Empty));
        mock.Setup(s => s.ArchiveProductFileAsync(It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync(Result<string>.Success(string.Empty));
        mock.Setup(s => s.DeleteProductFolderAsync(It.IsAny<int>()))
            .ReturnsAsync(Result.Success());
        return mock;
    }

    private static ProductService CreateService(
        DbContextOptions<ApplicationDbContext> options,
        Mock<IProductAssetService>? assetMock = null)
    {
        assetMock ??= CreateAssetMock();
        return new ProductService(
            new TestDbContextFactory(options),
            assetMock.Object,
            NullLogger<ProductService>.Instance);
    }

    private static async Task<int> SeedCategoryAsync(ApplicationDbContext db, string name = "Taktyka")
    {
        var category = new ProductCategory
        {
            Name = name,
            Icon = "Icons.Material.Filled.Shield",
            ColorGradient = "linear-gradient(135deg, #1A2030, #2E7D32)"
        };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();
        return category.Id;
    }

    [Fact]
    public async Task CreateAsync_StoresCoverImageUrl_AsProvided()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var categoryId = await SeedCategoryAsync(db);
        var model = new CreateProductModel
        {
            Name = "Konspekt", Description = "Opis", Content = "Treść",
            Price = 49.99m, CoverImageUrl = "/img/cover.jpg",
            CategoryId = categoryId, Rating = 4.5m
        };

        var result = await service.CreateAsync(model);

        Assert.True(result.IsSuccess);
        var saved = await db.Products.AsNoTracking().FirstAsync();
        Assert.Equal("/img/cover.jpg", saved.CoverImageUrl);
    }

    [Fact]
    public async Task CreateAsync_GeneratesThumbnailsFromCoverImageUrl()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var categoryId = await SeedCategoryAsync(db);
        var model = new CreateProductModel
        {
            Name = "Konspekt", Description = "Opis", Content = "Treść",
            Price = 49.99m, CoverImageUrl = "/img/cover.jpg",
            CategoryId = categoryId, Rating = 4.5m
        };

        var result = await service.CreateAsync(model);

        Assert.True(result.IsSuccess);
        var saved = await db.Products.AsNoTracking().FirstAsync();
        Assert.Equal("/img/cover.jpg-480x270", saved.ThumbnailSmUrl);
        Assert.Equal("/img/cover.jpg-800x450", saved.ThumbnailMdUrl);
        assetMock.Verify(s => s.GenerateCoverThumbnailsAsync(saved.Id, "/img/cover.jpg"), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_EmptyCoverImageUrl_ThumbnailsAreNull()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var model = new CreateProductModel
        {
            Name = "Produkt", Description = "Opis", Content = "Treść",
            Price = 10m, CoverImageUrl = string.Empty
        };

        await service.CreateAsync(model);

        var saved = await db.Products.AsNoTracking().FirstAsync();
        Assert.Null(saved.ThumbnailSmUrl);
        Assert.Null(saved.ThumbnailMdUrl);
    }

    [Fact]
    public async Task CreateAsync_IsActiveDefaultsToTrue_WhenNotSet()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var model = new CreateProductModel
        {
            Name = "Produkt", Description = "Opis", Content = "Treść",
            Price = 10m, CoverImageUrl = "/img/c.jpg"
        };

        await service.CreateAsync(model);

        var saved = await db.Products.AsNoTracking().FirstAsync();
        Assert.True(saved.IsActive);
    }

    [Fact]
    public async Task UpdateAsync_RegeneratesThumbnails_WhenCoverImageUrlChanges()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var existing = new Product
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/old.jpg",
            ThumbnailSmUrl = "/img/old-480x270",
            ThumbnailMdUrl = "/img/old-800x450"
        };
        db.Products.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateProductModel
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/new.jpg"
        };

        var result = await service.UpdateAsync(existing.Id, model);

        Assert.True(result.IsSuccess);
        var updated = await db.Products.AsNoTracking().FirstAsync();
        Assert.Equal("/img/new.jpg", updated.CoverImageUrl);
        Assert.Equal("/img/new.jpg-480x270", updated.ThumbnailSmUrl);
        Assert.Equal("/img/new.jpg-800x450", updated.ThumbnailMdUrl);
        assetMock.Verify(s => s.ArchiveCoverAsync(existing.Id, "/img/old.jpg"), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_DoesNotRegenerateThumbnails_WhenCoverImageUrlUnchanged()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var existing = new Product
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/c.jpg",
            ThumbnailSmUrl = "/img/sm.jpg",
            ThumbnailMdUrl = "/img/md.jpg"
        };
        db.Products.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateProductModel
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/c.jpg"
        };

        await service.UpdateAsync(existing.Id, model);

        assetMock.Verify(s => s.GenerateCoverThumbnailsAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
        assetMock.Verify(s => s.ArchiveCoverAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ArchivesOldFile_WhenFilePathChanges()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var existing = new Product
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/c.jpg",
            FilePath = "/products/1/file.pdf"
        };
        db.Products.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateProductModel
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/c.jpg",
            FilePath = "/products/1/file-new.pdf"
        };

        await service.UpdateAsync(existing.Id, model);

        assetMock.Verify(s => s.ArchiveProductFileAsync(existing.Id, "/products/1/file.pdf"), Times.Once);
        var updated = await db.Products.AsNoTracking().FirstAsync();
        Assert.Equal("/products/1/file-new.pdf", updated.FilePath);
    }

    [Fact]
    public async Task UpdateAsync_DoesNotArchiveFile_WhenFilePathUnchanged()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var assetMock = CreateAssetMock();
        var service = CreateService(options, assetMock);
        var existing = new Product
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/c.jpg",
            FilePath = "/products/1/file.pdf"
        };
        db.Products.Add(existing);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var model = new CreateProductModel
        {
            Name = "P", Description = "D", Content = "C", Price = 1m,
            CoverImageUrl = "/img/c.jpg",
            FilePath = "/products/1/file.pdf"
        };

        await service.UpdateAsync(existing.Id, model);

        assetMock.Verify(s => s.ArchiveProductFileAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFound_WhenProductDoesNotExist()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = CreateService(options);
        var model = new CreateProductModel { Name = "X", Description = "X", Content = "X", Price = 1m };

        var result = await service.UpdateAsync(999, model);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
