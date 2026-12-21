using Godot;

namespace Qhlc.Game;

/// <summary>斬騎飛劍（13028）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 按攻击方向先后交叉出剑，两次剑声独立于伤害结算。
/// 对照 TFlyingSword。声音调用：WB0007.WAV。
/// </remarks>
internal sealed class Skill13028(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ReleaseSound = 0;
        RepeatedSounds.Add(0.9);
        PlayImpactSound = false;
        Each(0, Face(10421, 10422));
        Each(0.9, Face(10422, 10421));
        React(0.45, 0.45, Cast.Forward * 15, 8);
        React(0.9, 0.6, Cast.Forward * 32, 24, true);
        return 0.45;
    }
}
