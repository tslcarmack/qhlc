using Godot;

namespace Qhlc.Game;

// The seal owns the opening timer. All later frame gates are relative to its end.
/// <summary>元素技能先播放起手法阵，再以释放时刻为基准为每个目标排程。</summary>
internal abstract class ElementPlayback(SkillContext cast, int? delayMs = null, int? sealX = null) : SkillPlayback(cast)
{
    protected sealed override double Schedule()
    {
        var seal = Cast.Program.Spawns[0];
        var duration = Emit(seal with { X = sealX ?? seal.X }, Cast.Caster, 0);
        var release = delayMs / 1000.0 ?? duration;
        return Cast.Targets.Max(target => Release(target, release));
    }

    protected abstract double Release(Vector2 target, double start);
}
