using Godot;

namespace Qhlc.Game;

/// <summary>紅蓮業火（21003）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 火阵半秒后飞出主火球，五层尾焰错开起始帧，抵达后三点爆燃。
/// 对照 TRedlotusFire。
/// </remarks>
internal sealed class Skill21003(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10078);
        Show(Cast.Caster, 0.5, 10367);
        var hit = Volley(0.5, 10368);
        int[] firstFrames = [1, 5, 10, 15, 5];
        foreach (var target in Cast.Targets)
        {
            for (var i = 0; i < firstFrames.Length; i++)
            {
                var offset = Vector2.Up * (i - 2) * 13 * Cast.Scale;
                var flame = Layer(10133) with { First = firstFrames[i], Last = 16 };
                Cast.Player.AddParticle(flame, target + offset, 0.5, Cast.Caster, hit - 0.5, scale: Cast.Scale);
            }
            for (var i = -1; i <= 1; i++)
                Emit(Layer(10104) with { Interval = i == 1 ? 60 : 50 }, target + Vector2.Right * i * 28 * Cast.Scale, hit);
        }
        React(hit, 0.9, Cast.Forward * 36, 30, true);
        return hit;
    }
}
