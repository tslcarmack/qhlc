using Qhlc.Core.Nts;

namespace Qhlc.Core.Tests;

/// <summary>全包核对变长记录与引用，避免只适配剧情图的固定偏移。</summary>
[Trait("TraceId", "TEST-0020")]
public sealed class EveArchiveTests
{
    [Fact]
    public void AllEntriesResolveScriptAndDestinationKeys()
    {
        var archive = new EveArchive(NtsPaths.ResolveAssetsRoot());
        Assert.Equal(3673, archive.AreaIds.Count);
        var scripts = 0;
        var targets = 0;
        var counts = new int[3];
        foreach (var id in archive.AreaIds)
        {
            var map = archive.Read(id);
            scripts += map.Scripts.Count;
            targets += map.Destinations.Count;
            foreach (var gate in map.Triggers)
                counts[Math.Min(2, map.Warps(gate).DistinctBy(w => w.Target.Key).Count())]++;
        }
        Assert.Equal(23007, scripts);
        Assert.Equal(8367, targets);
        Assert.Equal(new[] { 1561, 7399, 245 }, counts);
    }

    [Fact]
    public void SparseEventsAndConditionalWarpsKeepTheirOwnKeys()
    {
        var archive = new EveArchive(NtsPaths.ResolveAssetsRoot());
        var map = archive.Read(12000);
        var road = Assert.Single(map.Warps(map.Triggers.Single(t => t.Id == 10)));
        Assert.Equal(16, road.EventId);
        Assert.Equal(new EveDestination(14, 12421, 12421, 8, 41, 7), road.Target);
        var pass = archive.Read(12421);
        Assert.Equal(new[] { 10965, 10965, 10966 }, pass.Warps(pass.Triggers.Single(t => t.Id == 3)).Select(w => w.Target.MapB));
        Assert.Throws<InvalidDataException>(() => archive.Read(-1));
    }

    [Fact]
    public void TruncatedOrDanglingReferencesFailWithinEntry()
    {
        var archive = NtsArchive.Open(Path.Combine(NtsPaths.DataDirectory(NtsPaths.ResolveAssetsRoot()), "eve.Emg"));
        Assert.True(archive.TryReadEntry("10851.eve", out var data));
        Assert.Throws<InvalidDataException>(() => EveArchive.Parse(data.AsSpan(0, data.Length / 2)));
        // 本图第二个触发区引用事件 1，改成没有对应脚本的 0。
        Assert.Equal(1, data[1296]);
        data[1296] = 0;
        Assert.Throws<InvalidDataException>(() => EveArchive.Parse(data));
    }
}
