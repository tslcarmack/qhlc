using Godot;

namespace Qhlc.Game;

/// <summary>雷火召臨（12030）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 法阵与电光同时起势，一秒后引雷，四道烟尘围住落点并接地裂。
/// 对照 TThunderFire。声音调用：WA0087.WAV。
/// </remarks>
internal sealed class Skill12030(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10078, 10362);
        Show(Center, 1, 10412, 10050);
        ImpactSounds.Add(1);
        for (var i = 0; i < 4; i++)
            Show(Center + Vector2.Right.Rotated(i * Mathf.Pi / 2) * 60 * Cast.Scale, 1.2, 10016);
        Each(1.7, 10121);
        React(2, 0.8, Cast.Forward * 24, 30, true);
        return 2;
    }
}
