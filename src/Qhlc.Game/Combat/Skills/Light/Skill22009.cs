using Godot;

namespace Qhlc.Game;

/// <summary>光速投擲（22009）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 四百毫秒后掷出光轮，三道残影分别按不同速度播放，后两段每隔半秒响一次。
/// 对照 TLightThrow。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill22009(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var disc = Layer(10840);
        Emit(disc, Cast.Caster, 0, 0.4);
        var hit = Fly(disc with { Mode = 3, Interval = 30 }, Cast.Caster, Center, 0.4);
        foreach (var interval in new[] { 200, 300, 400 })
            Emit(Layer(10841) with { Interval = interval }, Center, hit);
        Each(hit + 0.5, 10842);
        Each(hit + 1, 10843, 10844, 10845);
        ImpactSounds.AddRange([hit + 0.5, hit + 1]);
        React(hit, 0.5, Cast.Forward * 18, 8);
        React(hit + 1, 0.62, Cast.Forward * 38, 25, true);
        return hit;
    }
}
