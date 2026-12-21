using Godot;

namespace Qhlc.Game;

/// <summary>两侧刀光同时展开，五十和一百五十毫秒处追加斩击，最后飞向落点。</summary>
internal abstract class CrossCutPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var mountain = Cast.Skill.PresentationId == 13029;
        var cut = mountain ? 10342 : 10923;
        ImpactSounds.Add(0);
        PlayImpactSound = false;
        foreach (var side in new[] { -1, 1 })
        {
            var at = Cast.Caster + Vector2.Right * side * 24 * Cast.Scale;
            Show(at, 0, cut);
            if (mountain)
            {
                var frame = side == -1 ? 4 : 5;
                Emit(Layer(10171) with { First = frame, Last = frame }, at, 0, 0.15);
            }
        }
        Show(Cast.Caster, 0.05, cut);
        Show(Cast.Caster, 0.15, cut);
        var hit = Volley(0.15, mountain ? 10419 : 10925);
        Each(hit, mountain ? 10435 : 10926);
        if (mountain)
            foreach (var target in Cast.Targets) Emit(Layer(10171) with { First = 6, Last = 6 }, target, hit);
        React(hit, 0.52, Cast.Forward * 27, 14);
        return hit;
    }
}
