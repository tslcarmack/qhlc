using Godot;

namespace Qhlc.Game;

/// <summary>冰牙刃（21006）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 起手三层同时展开，半秒后四刃并进，冰锥在目标位置收尾。
/// 对照 TThreeSidesIceSwords。
/// </remarks>
internal sealed class Skill21006(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10273, 10337, 10344);
        foreach (var target in Cast.Targets)
            foreach (var id in new[] { Face(10307, 10306), 10009, 10013, 10014 })
                Cast.Player.AddParticle(Layer(id), target, 0.5, Cast.Caster, 0.5, scale: Cast.Scale);
        Each(1, 10287);
        React(1, 0.65, Cast.Forward * 24, 16);
        return 1;
    }
}
