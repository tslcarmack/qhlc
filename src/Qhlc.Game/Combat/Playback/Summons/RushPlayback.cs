using Godot;

namespace Qhlc.Game;

/// <summary>凤凰与白虎共用的冲锋轨迹和目标后退表现。</summary>
internal abstract class RushPlayback(SkillContext cast, RushProfile profile) : SummonPlayback(cast)
{
    private readonly Vector2[] _recoil = cast.Views.Select(_ => cast.Forward * Random.Shared.Next(100, 150) * cast.Scale).ToArray();
    protected abstract double ImpactTime(double launch, double arrival);
    protected abstract double WaveTime(double launch, double arrival, int step);

    protected override double Schedule()
    {
        Charge(profile.Charge);
        var facing = profile.Facing[Cast.Team];
        var body = Cast.Strip(facing.Sprite);
        var origin = Large ? Cast.RankCenter(Cast.Team, 1) : Cast.Home;
        var from = origin + new Vector2(facing.X, facing.Y) * Cast.Scale;
        var destination = Large || profile.Range == 700 ? Cast.RankCenter(Cast.Team, 1) : Cast.Primary;
        var to = destination + (Cast.Forward * profile.Range).Round() * Cast.Scale;
        // The light counter checks 25 before incrementing, then holds for 1000 ms.
        var fade = (25 - profile.InitialLight) * 0.07;
        var reveal = fade + 0.07;
        var launch = reveal + 1;
        ReleaseSound = 0;
        FollowSound = launch;
        if (profile.First > 1)
        {
            Emit(body, from, 0, reveal, fade);
            Emit(body with { Last = profile.First - 1 }, from, reveal, 1);
        }
        else Emit(body, from, 0, launch, fade);
        var arrival = Fly(body with
        {
            Mode = profile.Mode,
            First = profile.First,
            Last = profile.Last,
            PixelsPerMs = profile.Speed
        }, from, to, launch);

        // 0x647b1d / 0x6898e0: two tracks converge on the selected cell at step 4.
        for (var step = Large ? 1 : Small ? 3 : 2; step <= 4; step++)
        {
            var at = WaveTime(launch, arrival, step);
            foreach (var point in WavePoints(step))
            {
                Emit(Cast.Strip(profile.Trail[0]) with { X = 5 }, point, at);
                Emit(Cast.Strip(profile.Trail[1]) with { X = 5 }, point, at);
                Emit(Cast.Strip(profile.Trail[2]) with { X = Random.Shared.Next(30), Y = Random.Shared.Next(30) }, point, at);
            }
        }
        var impact = ImpactTime(launch, arrival);
        foreach (var target in Cast.Targets) Emit(Cast.Strip(profile.Hit), target, WaveTime(launch, arrival, 3));
        FinishAt = Math.Max(arrival, impact + 1);
        return impact;
    }

    private IEnumerable<Vector2> WavePoints(int step)
    {
        var t = (step - 1) / 3f;
        if (Large)
        {
            // 0x64648a / 0x646725: two fixed field tracks, four samples each.
            var end = Cast.Team == 0 ? Cast.Field(200, 243) : Cast.Field(632, 471);
            yield return (Cast.Team == 0 ? Cast.Field(365, 514) : Cast.Field(497, 176)).Lerp(end, t);
            yield return (Cast.Team == 0 ? Cast.Field(746, 318) : Cast.Field(103, 378)).Lerp(end, t);
        }
        else if (Small) yield return Cast.Caster.Lerp(Cast.Primary, t);
        else
        {
            var spread = (new Vector2(1, -0.4925f).Normalized() * (50 * (5 - step))).Round() * Cast.Scale;
            yield return (Cast.Home + spread).Lerp(Cast.Primary, t);
            yield return (Cast.Home - spread).Lerp(Cast.Primary, t);
        }
    }

    protected override void Update()
    {
        if (Elapsed < HitAt) return;
        var progress = Math.Clamp((float)(Elapsed - HitAt), 0, 1);
        for (var i = 0; i < _recoil.Length; i++)
        {
            var target = Cast.Views[i];
            if (!WasHit(target)) continue;
            target.SkillMotion.Position = target.Alive ? _recoil[i] * Mathf.Sin(Mathf.Pi * progress) : Vector2.Zero;
        }
    }
}
