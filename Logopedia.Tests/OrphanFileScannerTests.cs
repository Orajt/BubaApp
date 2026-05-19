using Logopedia.Tests.Helpers;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Runtime.InteropServices;

namespace Logopedia.Tests;

public class OrphanFileScannerTests : IDisposable
{
    private readonly string _webRoot;
    private readonly string _basePath;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public OrphanFileScannerTests()
    {
        _webRoot = Path.Combine(Path.GetTempPath(), $"orphan-test-web-{Guid.NewGuid()}");
        _basePath = Path.Combine(Path.GetTempPath(), $"orphan-test-base-{Guid.NewGuid()}");
        Directory.CreateDirectory(_webRoot);
        Directory.CreateDirectory(_basePath);

        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
    }

    public void Dispose()
    {
        if (Directory.Exists(_webRoot))
            Directory.Delete(_webRoot, recursive: true);
        if (Directory.Exists(_basePath))
            Directory.Delete(_basePath, recursive: true);
    }

    private OrphanFileScanner CreateScanner()
    {
        var resolverMock = new Mock<IProductFilePathResolver>();
        resolverMock.Setup(r => r.AbsoluteBasePath).Returns(_basePath);
        return new OrphanFileScanner(
            new TestDbContextFactory(_options),
            resolverMock.Object,
            NullLogger<OrphanFileScanner>.Instance);
    }

    private string CreateWebFolder(params string[] segments)
    {
        var path = Path.Combine(new[] { _webRoot }.Concat(segments).ToArray());
        Directory.CreateDirectory(path);
        return path;
    }

    private string CreateBaseFolder(params string[] segments)
    {
        var path = Path.Combine(new[] { _basePath }.Concat(segments).ToArray());
        Directory.CreateDirectory(path);
        return path;
    }

    [Fact]
    public async Task ScanAndDeleteAsync_DeletesArticleFolder_WhenIdNotInDb()
    {
        await using var db = new ApplicationDbContext(_options);
        db.Articles.Add(new Article { Id = 1, Title = "A", Slug = "a" });
        await db.SaveChangesAsync();

        var keepDir = CreateBaseFolder(WwwrootPaths.ArticlesRoot, "1");
        var orphanDir = CreateBaseFolder(WwwrootPaths.ArticlesRoot, "999");

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(1, report.DeletedArticleFolders);
        Assert.True(Directory.Exists(keepDir));
        Assert.False(Directory.Exists(orphanDir));
        Assert.Empty(report.Errors);
    }

    [Fact]
    public async Task ScanAndDeleteAsync_SkipsArticleFolders_StartingWithUnderscore()
    {
        var draftsDir = CreateBaseFolder(WwwrootPaths.ArticlesRoot, WwwrootPaths.DraftsFolder);

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(0, report.DeletedArticleFolders);
        Assert.True(Directory.Exists(draftsDir));
    }

    [Fact]
    public async Task ScanAndDeleteAsync_IgnoresArticleFolders_WithNonNumericNames()
    {
        var weirdDir = CreateBaseFolder(WwwrootPaths.ArticlesRoot, "not-a-number");

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(0, report.DeletedArticleFolders);
        Assert.True(Directory.Exists(weirdDir));
    }

    [Fact]
    public async Task ScanAndDeleteAsync_DeletesProductFolder_WhenIdNotInDb_FromBasePath()
    {
        await using var db = new ApplicationDbContext(_options);
        db.Products.Add(new Product { Id = 5, Name = "P", Description = "D", Content = "C", Price = 1m });
        await db.SaveChangesAsync();

        var keepDir = CreateBaseFolder(WwwrootPaths.ProductsRoot, "5");
        var orphanDir = CreateBaseFolder(WwwrootPaths.ProductsRoot, "42");

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(1, report.DeletedProductFolders);
        Assert.True(Directory.Exists(keepDir));
        Assert.False(Directory.Exists(orphanDir));
    }

    [Fact]
    public async Task ScanAndDeleteAsync_LeavesProductFolders_UnderWebRoot_Untouched()
    {
        var webProducts = CreateWebFolder(WwwrootPaths.ProductsRoot, "42");

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(0, report.DeletedProductFolders);
        Assert.True(Directory.Exists(webProducts));
    }

    [Fact]
    public async Task ScanAndDeleteAsync_DeletesOldDrafts_OlderThan7Days()
    {
        var staleDir = CreateBaseFolder(WwwrootPaths.ArticlesRoot, WwwrootPaths.DraftsFolder, Guid.NewGuid().ToString());
        var freshDir = CreateBaseFolder(WwwrootPaths.ArticlesRoot, WwwrootPaths.DraftsFolder, Guid.NewGuid().ToString());
        Directory.SetCreationTimeUtc(staleDir, DateTime.UtcNow.AddDays(-8));
        Directory.SetCreationTimeUtc(freshDir, DateTime.UtcNow.AddDays(-1));

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(1, report.DeletedDrafts);
        Assert.False(Directory.Exists(staleDir));
        Assert.True(Directory.Exists(freshDir));
    }

    [Fact]
    public async Task ScanAndDeleteAsync_ReturnsZero_WhenRootsMissing()
    {
        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(0, report.DeletedArticleFolders);
        Assert.Equal(0, report.DeletedProductFolders);
        Assert.Equal(0, report.DeletedDrafts);
        Assert.Empty(report.Errors);
    }

    [Fact]
    public async Task ScanAndDeleteAsync_LeavesSeedItemsRootUntouched()
    {
        var seedDir = CreateWebFolder(WwwrootPaths.LegacySeedRoot, "abc");

        var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

        Assert.Equal(0, report.DeletedArticleFolders);
        Assert.Equal(0, report.DeletedProductFolders);
        Assert.True(Directory.Exists(seedDir));
    }

    [Fact]
    public async Task ScanAndDeleteAsync_continues_on_individual_folder_error()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && !RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return;

        var deletable = CreateBaseFolder(WwwrootPaths.ArticlesRoot, "100");
        var blocked = CreateBaseFolder(WwwrootPaths.ArticlesRoot, "101");
        File.WriteAllText(Path.Combine(blocked, "file.txt"), "x");
        File.SetUnixFileMode(blocked, UnixFileMode.None);

        try
        {
            var report = await CreateScanner().ScanAndDeleteAsync(CancellationToken.None);

            Assert.False(Directory.Exists(deletable));
            Assert.NotEmpty(report.Errors);
        }
        finally
        {
            File.SetUnixFileMode(blocked,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
