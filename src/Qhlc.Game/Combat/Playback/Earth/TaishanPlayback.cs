using Godot;

namespace Qhlc.Game;

/// <summary>泰山压顶的落下与命中时间轴。</summary>
internal class TaishanPlayback(SkillContext cast) : SkillPlayback(cast)
{
    private double _clear;
    protected override double Schedule()
    {
        // 0x62ebbc targets y+20 but 0x62edac replaces the rock as it crosses the feet.
        var charge = Emit(Cast.Strip(10080), Cast.Caster, 0);
        var rock = Cast.Strip(10015);
        var hit = Fly(rock, Cast.Primary + Vector2.Up * 200 * Cast.Scale, Cast.Primary, charge);
        var dust = Emit(Cast.Strip(10016), Cast.Primary, hit);
        Emit(rock with { Mode = 1, Y = 6 }, Cast.Primary, hit, dust);
        _clear = hit + dust;
        FinishAt = _clear + 0.1;
        return hit;
    }

    protected override void Update()
    {
        if (Cast.Views.Count == 0) return;
        var height = Math.Clamp((float)((HitAt - Elapsed) * 0.3 * 1000 / 90), 0, 1);
        if (Elapsed >= _clear) height = Math.Clamp((float)((Elapsed - _clear) / 0.1), 0, 1);
        Cast.Views[0].SkillMotion.Scale = new Vector2(1, Math.Max(0.001f, Mathf.Round(height * 10) / 10));
    }
}
