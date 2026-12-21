using Godot;

namespace Qhlc.Game;

/// <summary>強弓井欄（20038）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 按方向选择一支弓箭，落地后播放六帧击中图。发射时点为本地适配值。
/// 对照 TStrongArrowTower。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20038(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var arrow = Layer(Face(10053, 10054)) with { Mode = 4, Frames = 6, First = 1, Last = 6 };
        var travel = Cast.Targets.Max(p => Cast.Player.FlightTime(Cast.Caster, p, arrow.PixelsPerMs));
        foreach (var target in Cast.Targets)
        {
            Cast.Player.AddParticle(arrow, target, 0.18, Cast.Caster, travel, scale: Cast.Scale);
            Emit(Layer(10466) with { Frames = 6, Last = 6, Interval = 40 }, target, 0.18 + travel);
        }
        React(0.18 + travel, 0.4, Cast.Forward * 20, 8);
        return 0.18 + travel;
    }
}
