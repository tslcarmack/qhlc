using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

public class NpcJmaTests
{
    private static string? AssetsRoot()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        return File.Exists(Path.Combine(NtsPaths.JmaDirectory(root), "001.jma")) ? root : null;
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void ZhangJiao_ModelId_Is_001_Block_1051()
    {
        var root = AssetsRoot();
        if (root is null) return;
        var zhang = NpcTable.Load(root).Single(n => n.Id == 10001);
        Assert.Equal(1051, zhang.ModelId);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void DefaultEnemyBlocks_ReadBattleIdle()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NtsJma.TryReadNpcSequence(root, 1156, 17, out var bandit));
        Assert.True(bandit.Length > 0);
        Assert.True(NtsJma.TryGetNpcSeqFrameCount(root, 1066, 17, out var n) && n > 0);
        Assert.True(NtsJma.NpcHasBattleSlots(root, 1156));
        Assert.True(NtsJma.NpcHasBattleSlots(root, 1066));
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void ShardOnlyBlock_1729_CanReadIdle()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NtsJma.TryReadNpcFrame(root, 1729, 17, 0, out var frame));
        Assert.True(frame.Raster.Width > 0 && frame.Raster.Height > 0);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void Block_1156_HasNoBowSlot()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.False(NtsJma.TryGetNpcSeqFrameCount(root, 1156, 45, out var count) && count > 0);
    }
}
