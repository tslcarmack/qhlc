using Godot;

namespace Qhlc.Game;

/// <summary>左龍爪（20018）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 三百毫秒后左爪出击，间隔十毫秒追加第二声。
/// 对照 TLeftClaw。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill20018(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ImpactSounds.AddRange([0.3, 0.31]);
        PlayImpactSound = false;
        var hit = Volley(0.3, 10093);
        React(hit, 0.65, Cast.Forward * 30, 16);
        return hit;
    }
}
