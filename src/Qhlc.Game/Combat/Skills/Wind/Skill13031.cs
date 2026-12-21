using Godot;

namespace Qhlc.Game;

/// <summary>風擎雷鳴（13031）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 雷云展开一秒后分两波放电，第二波间隔六百毫秒。
/// 对照 TFlashingStiffWind。声音调用：WA0087.WAV、WB0012.WAV。
/// </remarks>
internal sealed class Skill13031(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Center, 0, 10524);
        ImpactSounds.Add(0);
        FollowSound = 1;
        foreach (var target in Cast.Targets)
        {
            var start = target + Vector2.Up * 210 * Cast.Scale;
            foreach (var at in new[] { 1.0, 1.6 })
                Cast.Player.AddParticle(Layer(10525), target, at, start, 0.6, scale: Cast.Scale);
        }
        React(1.6, 0.45, Cast.Forward * 16, 14);
        React(2.2, 0.5, Cast.Forward * 26, 20);
        return 1.6;
    }
}
