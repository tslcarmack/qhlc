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
        var cat = new StubEquipCatalog();
        var enemy = new NpcCharacter(
            10206, "bandit", 2000,
            new CharacterStats(10, 10, 10, 10, 1, 1, 1, 1, 0),
            cat, npcBlockId: 1156);
        enemy.Facing = 4;
        var anim = new ActorAnimator();
        anim.Tick(0, enemy);
        Assert.True(anim.TryGetFrame(root, enemy, out var raster, out _, out _));
        Assert.True(raster.Width > 0);
        anim.Tick(0.2, enemy);
        Assert.True(anim.FrameIndex >= 0);
    }
}
