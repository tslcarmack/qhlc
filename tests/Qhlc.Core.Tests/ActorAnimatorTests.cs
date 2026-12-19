using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

public class ActorAnimatorTests
{
    [Fact]
    [Trait("TraceId", "TEST-0005")]
    public void Stick_facing_keeps_walk_frame_phase()
    {
        var anim = new ActorAnimator();
        var cat = new StubEquipCatalog();
        var c = new PlayerCharacter(1, "t", 2000, new CharacterStats(10, 10, 10, 10, 1, 1, 1, 1, 0), cat);
        c.Behavior = BehaviorState.Walk;
        c.Facing = 6;
        anim.NotifyFacing(6);
        anim.ForceFrameForTest(2);
        anim.NotifyFacing(6);
        Assert.Equal(2, anim.FrameIndex);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void Npc_idle_advances_stand_frames()
    {
        var root = Qhlc.Core.Nts.NtsPaths.ResolveAssetsRoot();
        if (!File.Exists(Path.Combine(Qhlc.Core.Nts.NtsPaths.JmaDirectory(root), "001.jma")))
            return;
        const int npcBlockId = 1156;
        const int standSlot = 12;
        Assert.True(Qhlc.Core.Nts.NtsJma.TryGetNpcSeqFrameCount(root, npcBlockId, standSlot, out var count));
        Assert.True(count > 0);

        var cat = new StubEquipCatalog();
        var enemy = new NpcCharacter(
            10206, "bandit", 2000,
            new CharacterStats(10, 10, 10, 10, 1, 1, 1, 1, 0),
            cat, npcBlockId: npcBlockId);
        enemy.Facing = 4;
        var anim = new ActorAnimator();
        anim.Tick(0, enemy);
        Assert.True(anim.TryGetFrame(root, enemy, out var firstRaster, out var firstOriginX, out var firstOriginY));
        Assert.True(firstRaster.Width > 0);
        var firstIndex = anim.FrameIndex;

        anim.Tick(0.2, enemy);
        Assert.True(anim.TryGetFrame(root, enemy, out var raster, out var originX, out var originY));
        if (count > 1)
        {
            if (anim.FrameIndex == firstIndex)
                anim.Tick(1.0, enemy);
            Assert.True(anim.TryGetFrame(root, enemy, out raster, out originX, out originY));
            Assert.NotEqual(firstIndex, anim.FrameIndex);
        }
        else
        {
            Assert.Equal(1, count);
            Assert.Equal(firstIndex, anim.FrameIndex);
        }

        var frameIndex = anim.FrameIndex % count;
        Assert.True(Qhlc.Core.Nts.NtsJma.TryReadNpcFrame(root, npcBlockId, standSlot, frameIndex, out var npcFrame));
        Assert.Equal(npcFrame.Raster.Width, raster.Width);
        Assert.Equal(npcFrame.Raster.Height, raster.Height);
        Assert.Equal(npcFrame.OffsetX, originX);
        Assert.Equal(npcFrame.OffsetY, originY);

        var firstFrameIndex = firstIndex % count;
        Assert.True(Qhlc.Core.Nts.NtsJma.TryReadNpcFrame(root, npcBlockId, standSlot, firstFrameIndex, out var firstNpcFrame));
        Assert.Equal(firstNpcFrame.Raster.Width, firstRaster.Width);
        Assert.Equal(firstNpcFrame.Raster.Height, firstRaster.Height);
        Assert.Equal(firstNpcFrame.OffsetX, firstOriginX);
        Assert.Equal(firstNpcFrame.OffsetY, firstOriginY);

        if (Qhlc.Core.Nts.NtsJma.TrySynthesizeFrame(root, 2000, standSlot, frameIndex, out var layered, out _, out _)
            && (layered.Width != npcFrame.Raster.Width || layered.Height != npcFrame.Raster.Height))
        {
            Assert.True(raster.Width != layered.Width || raster.Height != layered.Height);
        }
    }
}
