using Godot;

namespace Qhlc.Game;

/// <summary>暗刃起手一百毫秒后转为弧线飞行，接触时展开斩击层。</summary>
internal abstract class DarkBladePlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var blade = Layer(10817);
        Emit(blade, Cast.Caster, 0, 0.1);
        ImpactSounds.Add(0.1);
        PlayImpactSound = false;
        var hit = Fly(blade with { Mode = 4 }, Cast.Caster, Cast.Primary, 0.1);
        Each(hit, 10818);
        React(hit, 0.48, Cast.Forward * 22, 12);
        return hit;
    }
}
