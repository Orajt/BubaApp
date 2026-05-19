using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests;

public class CategoryServiceTests
{
    private static (ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options) CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new ApplicationDbContext(options), options);
    }

    private static async Task<ProductCategory> SeedCategoryAsync(ApplicationDbContext db, string name = "Taktyka", string iconName = "Shield")
    {
        var category = new ProductCategory
        {
            Name = name,
            IconName = iconName,
            Icon = "Icons.Material.Filled.Shield",
            ColorGradient = "linear-gradient(135deg, #1A2030, #2E7D32)"
        };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    private static async Task SeedProductForCategoryAsync(ApplicationDbContext db, int categoryId)
    {
        db.Products.Add(new Product
        {
            Name = "Konspekt testowy",
            CategoryId = categoryId,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    // GetByIdAsync

    [Fact]
    public async Task GetByIdAsync_ReturnsSuccess_WhenCategoryExists()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.GetByIdAsync(category.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(category.Name, result.Value!.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNotFound_WhenCategoryMissing()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.GetByIdAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    // CreateAsync

    [Fact]
    public async Task CreateAsync_PersistsCategory_WhenValid()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.CreateAsync("Motoryka", "DirectionsRun", "Icons.Material.Filled.DirectionsRun", "linear-gradient(135deg, #1A2030, #2E3D5C)");

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await db.ProductCategories.CountAsync());
        var saved = await db.ProductCategories.FirstAsync();
        Assert.Equal("Motoryka", saved.Name);
        Assert.Equal("Icons.Material.Filled.DirectionsRun", saved.Icon);
    }

    [Fact]
    public async Task CreateAsync_ReturnsValidationFailure_WhenNameEmpty()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.CreateAsync("", "Shield", "", "");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.NotNull(result.ValidationErrors);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "name");
        Assert.Equal(0, await db.ProductCategories.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_ReturnsValidationFailure_WhenNameTooLong()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));
        var longName = new string('A', 101);

        var result = await service.CreateAsync(longName, "Shield", "", "");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task CreateAsync_WhenIconNameIsEmpty_ReturnsValidationFailureForIconNameField()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.CreateAsync("Technika", "", "@Icons.Material.Filled.SportsSoccer", "linear-gradient(135deg, #2E5A00, #4A8B00)");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.NotNull(result.ValidationErrors);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "iconName");
        Assert.Equal(0, await db.ProductCategories.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_WhenIconNameExceeds64Characters_ReturnsValidationFailureForIconNameField()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));
        var longIconName = new string('x', 65);

        var result = await service.CreateAsync("Technika", longIconName, "@Icons.Material.Filled.SportsSoccer", "linear-gradient(135deg, #2E5A00, #4A8B00)");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.NotNull(result.ValidationErrors);
        var iconNameError = Assert.Single(result.ValidationErrors!, e => e.Field == "iconName");
        Assert.Contains("64", iconNameError.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenAllFieldsValid_PersistsIconName()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.CreateAsync("Technika", "SportsSoccer", "@Icons.Material.Filled.SportsSoccer", "linear-gradient(135deg, #2E5A00, #4A8B00)");

        Assert.True(result.IsSuccess);
        var saved = await db.ProductCategories.SingleAsync();
        Assert.Equal("SportsSoccer", saved.IconName);
    }

    // UpdateAsync

    [Fact]
    public async Task UpdateAsync_UpdatesAllFields_WhenValid()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.UpdateAsync(category.Id, "Technika", "SportsSoccer", "Icons.Material.Filled.SportsSoccer", "linear-gradient(135deg, #0A1020, #1E2D4C)");

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var updated = await db.ProductCategories.FindAsync(category.Id);
        Assert.Equal("Technika", updated!.Name);
        Assert.Equal("Icons.Material.Filled.SportsSoccer", updated.Icon);
        Assert.Equal("linear-gradient(135deg, #0A1020, #1E2D4C)", updated.ColorGradient);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFound_WhenCategoryMissing()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.UpdateAsync(999, "Technika", "Shield", "", "");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsValidationFailure_WhenNameEmpty()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.UpdateAsync(category.Id, "   ", "Shield", "", "");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "name");
    }

    [Fact]
    public async Task UpdateAsync_WhenIconNameIsWhitespace_ReturnsValidationFailureForIconNameField()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db, iconName: "OldName");
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.UpdateAsync(category.Id, "Technika", "   ", "icon", "gradient");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "iconName");
    }

    [Fact]
    public async Task UpdateAsync_WhenAllFieldsValid_UpdatesIconName()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db, iconName: "OldName");
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.UpdateAsync(category.Id, "Technika", "NewName", "icon", "gradient");

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var updated = await db.ProductCategories.FindAsync(category.Id);
        Assert.Equal("NewName", updated!.IconName);
    }

    // DeleteAsync

    [Fact]
    public async Task DeleteAsync_DeletesCategory_WhenNoProductsAssigned()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.DeleteAsync(category.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, await db.ProductCategories.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsConflict_WhenProductsAssigned()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var category = await SeedCategoryAsync(db);
        await SeedProductForCategoryAsync(db, category.Id);
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.DeleteAsync(category.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal(1, await db.ProductCategories.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNotFound_WhenCategoryMissing()
    {
        var (db, options) = CreateDb();
        using var _ = db;
        var service = new CategoryService(new TestDbContextFactory(options));

        var result = await service.DeleteAsync(999);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
