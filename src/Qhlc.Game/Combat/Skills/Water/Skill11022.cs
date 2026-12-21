using Godot;

namespace Qhlc.Game;

/// <summary>冰魄錐（11022）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 凝冰第九帧放出双锥，碎冰由快转慢，倒放凝冰后按朝向碎裂。
/// 对照 TFreezeVigor。声音调用：WA0072.WAV、WA0069.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill11022(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10012);
        ImpactSounds.Add(0);
        PlayImpactSound = false;
        Show(Cast.Caster, 0.45, 10019);
        FollowSounds.Add(0.45);
        foreach (var side in new[] { -1, 1 })
        {
            var offset = Vector2.Right * (side * 36 * Cast.Scale);
            foreach (var target in Cast.Targets)
            {
                Cast.Player.AddParticle(Layer(10287), target + offset, 0.45, Cast.Caster, 1.2, scale: Cast.Scale);
                Emit(Layer(10262), target + offset, 1.65);
                Emit(Layer(10262) with { Interval = 160 }, target + offset, 2.45);
            }
        }
        foreach (var target in Cast.Targets)
            Emit(Layer(10012) with { First = 13, Last = 1 }, target, 2.45);
        Each(3.1, Face(10112, 10111));
        foreach (var at in new[] { 1.65, 2.45, 3.1 }) Sound(at, "WB0002.WAV");
        React(1.65, 0.48, Cast.Forward * 18, 6);
        React(3.1, 0.48, Cast.Forward * 32, 18, true);
        return 1.65;
    }
}
