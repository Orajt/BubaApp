using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Logopedia.Tests.Helpers;

public sealed class TempWebRoot : IWebHostEnvironment, IDisposable
{
    public TempWebRoot()
    {
        WebRootPath = Path.Combine(Path.GetTempPath(), $"ds-test-{Guid.NewGuid()}");
        ContentRootPath = WebRootPath;
        Directory.CreateDirectory(WebRootPath);
    }

    public string WebRootPath { get; set; }
    public string EnvironmentName { get; set; } = "Test";
    public string ApplicationName { get; set; } = string.Empty;
    public string ContentRootPath { get; set; }
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

    public void Dispose()
    {
        if (Directory.Exists(WebRootPath))
            Directory.Delete(WebRootPath, recursive: true);
    }
}
