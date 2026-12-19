namespace Qhlc.Game;

/// <summary>在各目标位置播放缩小图层，等待最晚结束的图层。</summary>
internal class ShrinkPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        // This callback creates the target layer in the same phase as the seal.
        Emit(Cast.Strip(10077), Cast.Caster, 0);
        var layer = Cast.Strip(10003);
        return Cast.Targets.Max(target => Emit(layer, target, 0));
    }
}
