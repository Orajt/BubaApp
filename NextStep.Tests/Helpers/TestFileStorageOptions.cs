using NextStep.Infrastructure;
using Microsoft.Extensions.Options;

namespace NextStep.Tests.Helpers;

public static class TestFileStorageOptions
{
    public static IOptions<FileStorageOptions> ForTempRoot(string basePath)
        => Options.Create(new FileStorageOptions { BasePath = basePath });
}
