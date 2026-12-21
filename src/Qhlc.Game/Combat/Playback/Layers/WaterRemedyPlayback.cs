using Godot;

namespace Qhlc.Game;

/// <summary>清流、回魔和治疗：水阵第 16 帧开效果槽，清流的两段槽 6 不重叠。</summary>
internal abstract class WaterRemedyPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var seal = Layer(10070);
        Emit(seal with { X = 7 }, Cast.Caster, 0);
        var hit = 16 * seal.Interval / 1000.0;
        var layers = Cast.Program.Spawns.Where(s => s.Sprite != 10070).ToArray();
        var end = hit;
        foreach (var target in Cast.Targets)
        {
            var at = hit;
            foreach (var layer in layers)
            {
                var duration = Emit(layer, target, at);
                end = Math.Max(end, at + duration);
                if (layer.Sprite == 10022 && layer.First == 1) at += duration;
            }
        }
        if (Cast.Program.Spawns.Last().First == 29) Emit(Cast.Program.Spawns.Last(), Cast.Caster, end);
        return hit;
    }
}
