using Qhlc.Core.Nts;

namespace Qhlc.Core.Tests;

public class NpcJmaPlaybackTests
{
    private static string? AssetsRoot()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        return File.Exists(Path.Combine(NtsPaths.JmaDirectory(root), "001.jma")) ? root : null;
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void EnemyBow_FallsBackToTeamIdle()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NpcJmaPlayback.ResolveBattleSequence(root, 1156, requestedSeq: 45, team: 1, out var seq));
        Assert.Equal(17, seq);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void EnemyStrike_KeepsRequestedSlot()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NpcJmaPlayback.ResolveBattleSequence(root, 1156, requestedSeq: 35, team: 1, out var seq));
        Assert.Equal(35, seq);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void MapPresentStand_KeepsRequestedSlot()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NpcJmaPlayback.ResolveMapSequence(root, 1156, requestedSeq: 12, out var seq));
        Assert.Equal(12, seq);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void MapMissingMountSlot_FallsBackToLowestStand()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.False(NtsJma.TryGetNpcSeqFrameCount(root, 1156, 18, out _));
        Assert.True(NpcJmaPlayback.ResolveMapSequence(root, 1156, requestedSeq: 18, out var seq));
        Assert.InRange(seq, 8, 15);
        Assert.True(NtsJma.TryGetNpcSeqFrameCount(root, 1156, seq, out _));
        for (var stand = 8; stand < seq; stand++)
            Assert.False(NtsJma.TryGetNpcSeqFrameCount(root, 1156, stand, out _));
    }
}
