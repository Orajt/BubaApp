using Logopedia.Core.Common;
using MudBlazor;

namespace Logopedia.Tests.Common;

public class IconCodeHelperTests
{
    [Fact]
    public void TryParse_ReturnsTrue_AndSvgPayload_ForValidCode()
    {
        var ok = IconCodeHelper.TryParse(
            "Icons.Material.Filled.SportsSoccer",
            out var code, out var name, out var svg);

        Assert.True(ok);
        Assert.Equal("Icons.Material.Filled.SportsSoccer", code);
        Assert.Equal("SportsSoccer", name);
        Assert.Equal(Icons.Material.Filled.SportsSoccer, svg);
    }

    [Theory]
    [InlineData("@Icons.Material.Filled.SportsSoccer")]
    [InlineData("  Icons.Material.Filled.SportsSoccer  ")]
    [InlineData("@ Icons.Material.Filled.SportsSoccer")]
    public void TryParse_StripsLeadingAtAndWhitespace(string input)
    {
        Assert.True(IconCodeHelper.TryParse(input, out var code, out var name, out var svg));
        Assert.Equal("Icons.Material.Filled.SportsSoccer", code);
        Assert.Equal("SportsSoccer", name);
        Assert.Equal(Icons.Material.Filled.SportsSoccer, svg);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("Icons.Material.Filled.DoesNotExistXyz")]
    [InlineData("Icons.Material.Outlined.SportsSoccer")]
    [InlineData("SportsSoccer")]
    [InlineData("Icons.Material.Filled.")]
    [InlineData("Icons.Material.Filled.Foo.Bar")]
    public void TryParse_ReturnsFalse_ForInvalidInputs(string? input)
    {
        var ok = IconCodeHelper.TryParse(input, out var code, out var name, out var svg);

        Assert.False(ok);
        Assert.Equal(string.Empty, code);
        Assert.Equal(string.Empty, name);
        Assert.Equal(string.Empty, svg);
    }

    [Fact]
    public void Resolve_ReturnsSvgPath_ForValidCodeString()
    {
        var result = IconCodeHelper.Resolve("Icons.Material.Filled.SportsSoccer");
        Assert.Equal(Icons.Material.Filled.SportsSoccer, result);
    }

    [Fact]
    public void Resolve_PassesThrough_WhenInputIsRawSvgPath()
    {
        var svg = Icons.Material.Filled.Shield;
        var result = IconCodeHelper.Resolve(svg);
        Assert.Equal(svg, result);
    }

    [Fact]
    public void Resolve_FallsBackToArticleIcon_WhenCodeIsUnresolvable()
    {
        var result = IconCodeHelper.Resolve("Icons.Material.Filled.DoesNotExistXyz");
        Assert.Equal(Icons.Material.Filled.Article, result);
    }

    [Fact]
    public void Resolve_FallsBackToArticleIcon_WhenInputIsBlank()
    {
        Assert.Equal(Icons.Material.Filled.Article, IconCodeHelper.Resolve(""));
        Assert.Equal(Icons.Material.Filled.Article, IconCodeHelper.Resolve(null));
    }

    [Fact]
    public void RebuildFromEntity_PrefersStoredIcon_WhenItStartsWithIconsPrefix()
    {
        var result = IconCodeHelper.RebuildFromEntity("Icons.Material.Filled.Shield", "OldName");
        Assert.Equal("Icons.Material.Filled.Shield", result);
    }

    [Fact]
    public void RebuildFromEntity_StripsLeadingAt()
    {
        var result = IconCodeHelper.RebuildFromEntity("@Icons.Material.Filled.Shield", "OldName");
        Assert.Equal("Icons.Material.Filled.Shield", result);
    }

    [Fact]
    public void RebuildFromEntity_BuildsFromIconName_WhenStoredIconIsRawSvg()
    {
        var rawSvg = Icons.Material.Filled.Shield;
        var result = IconCodeHelper.RebuildFromEntity(rawSvg, "Shield");
        Assert.Equal("Icons.Material.Filled.Shield", result);
    }

    [Fact]
    public void RebuildFromEntity_ReturnsEmpty_WhenBothInputsBlank()
    {
        var result = IconCodeHelper.RebuildFromEntity(null, null);
        Assert.Equal(string.Empty, result);
    }
}
