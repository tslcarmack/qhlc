using Godot;

namespace Qhlc.Game;

/// <summary>狼星砲（10030）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>TToothedBall 0x65f548..0x65fcc9：双炮就位响 WA0084.wav，抛射、扬尘响 WA0066.wav，第三帧地裂。侧向落点按阵列投影换算。</remarks>
internal sealed class Skill10030(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var left = Cast.Team == 0;
        var cannon = Cast.Strip(left ? 10447 : 10448);
        var shell = Cast.Strip(left ? 10445 : 10446);
        Vector2 At(float x, float y) => Cast.Caster + new Vector2(x, y) * Cast.Scale;
        var a = left ? At(37, -48) : At(60, -40);
        var b = left ? At(-55, -5) : At(-30, 0);
        var ready = Fly(cannon, left ? At(90, -20) : At(15, -70), a, 0);
        Fly(cannon, left ? At(-5, 25) : At(-70, -30), b, 0);
        ReleaseSound = ready;
        var fire = cannon with { Mode = 1, Interval = 80, Last = 14 };
        Emit(fire, a, ready);
        Emit(fire, b, ready);
        var launch = ready + 10 * fire.Interval / 1000.0;
        var center = Cast.Primary;
        if (Cast.TargetRow == 0) center += Vector2.One * (left ? -50 : 60) * Cast.Scale;
        if (!left) center += Vector2.Left * 60 * Cast.Scale;
        var side = new Vector2(-60, 30).Normalized() * 60 * Cast.Scale;
        var muzzle = new Vector2(-80, -100) * Cast.Scale;
        var landing = Math.Max(Fly(shell, left ? a + muzzle : At(105, -15), center + side, launch),
            Fly(shell, left ? b + muzzle : At(40, 40), center - side, launch));
        ImpactSounds.Add(landing);
        PlayImpactSound = false;
        var dust = Cast.Strip(10016);
        var hit = landing + 3 * dust.Interval / 1000.0;
        foreach (var target in Cast.Targets)
        {
            Emit(dust, target, landing);
            Emit(Cast.Strip(10435) with { Interval = Random.Shared.Next(50, 200), Bottom = Random.Shared.Next(50, 100) }, target, hit);
            Emit(Cast.Strip(10010), target, hit);
        }
        React(hit, 0.8, Cast.Forward * 48, 40, fall: true);
        FinishAt = hit + 1;
        return hit;
    }
}
