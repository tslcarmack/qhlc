using Godot;

namespace Qhlc.Game;

/// <summary>神怒天誅（20045）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法声与神怒落点分开，落点按受击目标播放。
/// 对照 TWrath。声音调用：WB0023.WAV、WB0020.WAV。
/// </remarks>
internal sealed class Skill20045(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ReleaseSound = 0;
        Each(0.18, 10019);
        React(0.18, 0.55, Cast.Forward * 20, 16);
        return 0.18;
    }
}
