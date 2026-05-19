using Logopedia.Infrastructure;
using Microsoft.Extensions.Options;

namespace Logopedia.Tests.Helpers;

public static class TestFileStorageOptions
{
    public static IOptions<FileStorageOptions> ForTempRoot(string basePath)
        => Options.Create(new FileStorageOptions { BasePath = basePath });
}
