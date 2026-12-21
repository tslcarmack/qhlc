using Godot;

namespace Qhlc.Game;

/// <summary>龜速（20022）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 三段烟尘分别触发三次声音，减速状态只结算一次。
/// 对照 TTurtleLHand。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20022(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        for (var i = 0; i < 3; i++)
        {
            var at = 0.18 + i * 0.3;
            Each(at, 10016);
            if (i > 0) ImpactSounds.Add(at);
        }
        return 0.18;
    }
}
