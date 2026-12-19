namespace Qhlc.Core.Tests;

public class NtsGroundTests
{
    private static string? AssetsRoot()
    {
        var root = Qhlc.Core.Nts.NtsPaths.ResolveAssetsRoot();
        var data = Qhlc.Core.Nts.NtsPaths.DataDirectory(root);
        return File.Exists(Path.Combine(data, "Npc.Dat")) ? root : null;
    }

    [Fact]
    public void CanWalk_matches_column_major_rule()
    {
        var map = new Qhlc.Core.Nts.NtsMap(
            imgW: 40,
            imgH: 40,
            gw: 3,
            gh: 3,
            grid: new byte[] { 0, 1, 1, 0, 1, 1, 1, 1, 1 },
            tiles: Array.Empty<Qhlc.Core.Nts.NtsMapTile>());
        Assert.True(map.CanWalk(0, 0));
        Assert.False(map.CanWalk(0, 20));
        Assert.False(map.CanWalk(100, 0));
        Assert.False(map.CanWalk(-1, 0));
        Assert.False(map.CanWalk(0, -1));
    }

    [Fact]
    public void LoadFromGround_area10001_has_walkable_cells()
    {
        var root = AssetsRoot();
        if (root is null)
            return;

        var groundPath = Path.Combine(Qhlc.Core.Nts.NtsPaths.DataDirectory(root), "Ground.MMG");
        if (!File.Exists(groundPath))
            return;

        var map = Qhlc.Core.Nts.NtsMap.LoadFromGround(root, 10001);
        Assert.True(map.Tiles.Count >= 1);
        Assert.True(map.ImgW > 0 && map.ImgH > 0);

        var walkable = 0;
        for (var gx = 0; gx < map.Gw - 1; gx++)
        {
            for (var gy = 0; gy < map.Gh - 1; gy++)
            {
                if (map.Grid[gx * map.Gh + gy] == 0)
                    walkable++;
            }
        }

        Assert.True(walkable > 0);
    }

    [Fact]
    [Trait("TraceId", "TEST-0003")]
    public void LoadFromGround_area10001_parses_meta_objects()
    {
        var root = AssetsRoot();
        if (root is null)
            return;

        var groundPath = Path.Combine(Qhlc.Core.Nts.NtsPaths.DataDirectory(root), "Ground.MMG");
        if (!File.Exists(groundPath))
            return;

        // 10001.map: n2 = 1 (§03.6 / §05.2).
        var map = Qhlc.Core.Nts.NtsMap.LoadFromGround(root, 10001);
        Assert.Equal(109, map.Group);
        Assert.True(map.Objects.Count >= 1);
        Assert.True(map.Objects[0].Id >= 10000);
    }

    [Fact]
    public void Battlefield_is_full_size_with_transparent_edges_and_solid_floor()
    {
        var root = AssetsRoot();
        if (root is null) return;
        var gfx = new Qhlc.Core.Nts.NtsMapObjectGfx(root);
        Assert.Equal(101, Qhlc.Core.Nts.NtsMap.LoadFromGround(root, 10851).Group);
        Assert.True(gfx.TryLoadBattlefield(105, out var arena));
        Assert.Equal((800, 600), (arena.Width, arena.Height));
        Assert.Equal(0, arena.Rgba[3]);
        Assert.Equal(255, arena.Rgba[(300 * arena.Width + 400) * 4 + 3]);
        Assert.False(gfx.TryLoadBattlefield(0, out _));
    }
}
