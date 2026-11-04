using Qhlc.Core.Nts;

namespace Qhlc.Core.Tests;

public class ItemIconResolverTests
{
    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void ShortKnife_IconDecodesNonEmpty()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        Assert.True(ItemIconResolver.TryDecode(root, iconGroup: 0, iconId: 1013, out var raster));
        Assert.True(raster.Width > 0 && raster.Height > 0);
    }

    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void MissingIcon_ReturnsFalse()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        Assert.False(ItemIconResolver.TryDecode(root, 0, iconId: 999999, out _));
    }
}
