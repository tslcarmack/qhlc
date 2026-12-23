using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

public class ItemIconResolverTests
{
    [Theory]
    [Trait("TraceId", "TEST-0016")]
    [InlineData(27007, 1314)]
    [InlineData(27034, 1308)]
    [InlineData(10002, 1013)]
    public void CampaignItemsUseTableIconIds(int id, int expected)
    {
        var root = NtsPaths.ResolveAssetsRoot();
        Assert.True(ItemTable.TryGet(ItemTable.Load(root), id, out var row));
        Assert.Equal((0, expected), (row.IconGroup, row.IconId));
        Assert.True(ItemIconResolver.TryDecode(root, row.IconGroup, row.IconId, out var raster));
        Assert.NotEmpty(raster.Rgba);
    }

    [Fact]
    [Trait("TraceId", "TEST-0016")]
    public void NestedArchiveWorksWithoutFlatFiles()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        var pic = NtsPaths.PicDirectory(root);
        var temp = Directory.CreateTempSubdirectory("qhlc-icon-");
        try
        {
            var folder = temp.CreateSubdirectory("pic/item");
            var source = new[] { "item.BMg", "item/item.BMg", "item/0.BMg" }
                .Select(path => Path.Combine(pic, path)).First(File.Exists);
            File.Copy(source, Path.Combine(folder.FullName, "0.BMg"));
            Assert.True(ItemIconResolver.TryDecode(temp.FullName, 0, 1314, out var icon));
            Assert.NotEmpty(icon.Rgba);
        }
        finally { temp.Delete(true); }
    }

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
