using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Core.Tests;

public class NtsJmaWeaponOverrideTests
{
    private static bool AssetsReady(string root, out string jmaDir)
    {
        jmaDir = NtsPaths.JmaDirectory(root);
        return File.Exists(Path.Combine(jmaDir, "002.jma"))
            && File.Exists(Path.Combine(jmaDir, "001w.jma"));
    }

    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void WeaponBlockId_1039_synthesizes_on_whitelist_body_2000()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        if (!AssetsReady(root, out _))
            return;

        Assert.True(NtsJma.TrySynthesizeFrame(root, 2000, 0, 0, weaponBlockId: 1039, out var frame, out _, out _));
        Assert.True(frame.Width > 0 && frame.Height > 0);
        Assert.True(RgbaHasVisiblePixel(frame.Rgba));
    }

    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void WeaponBlockId_1039_changes_raster_vs_default_weapon()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        if (!AssetsReady(root, out _))
            return;

        Assert.True(NtsJma.TrySynthesizeFrame(root, 2000, 0, 0, weaponBlockId: 0, out var baseline, out _, out _));
        Assert.True(NtsJma.TrySynthesizeFrame(root, 2000, 0, 0, weaponBlockId: 1039, out var withKnife, out _, out _));
        Assert.False(RgbaSequenceEqual(baseline.Rgba, withKnife.Rgba));
    }

    [Fact]
    [Trait("TraceId", "TEST-0009")]
    public void ActorAnimator_TryGetFrame_reads_weapon_from_appearance_layers()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        if (!AssetsReady(root, out _))
            return;

        var cat = new ItemEquipCatalog(ItemTable.Load(root), WeapBodyTable.Load(root));
        var hero = new PlayerCharacter(
            1, "t", 2000, new CharacterStats(100, 100, 50, 50, 10, 10, 10, 10, 0), cat);
        var anim = new ActorAnimator();

        Assert.True(anim.TryGetFrame(root, hero, out var before, out _, out _));
        Assert.True(hero.TryEquip(10002, out _));
        anim.InvalidateAppearanceCache();
        Assert.True(anim.TryGetFrame(root, hero, out var after, out _, out _));
        Assert.False(RgbaSequenceEqual(before.Rgba, after.Rgba));
    }

    private static bool RgbaHasVisiblePixel(byte[] rgba)
    {
        for (var i = 3; i < rgba.Length; i += 4)
        {
            if (rgba[i] != 0)
                return true;
        }

        return false;
    }

    private static bool RgbaSequenceEqual(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
            return false;
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
                return false;
        }

        return true;
    }
}
