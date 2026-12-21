using Godot;

namespace Qhlc.Game;

/// <summary>按朝向和规格组织龙身分段、出现位置及爆发图层。</summary>
internal class DragonPlayback(SkillContext cast) : SummonPlayback(cast)
{
    private readonly int[] _heights = cast.Views.Select(_ => Random.Shared.Next(60, 75)).ToArray();

    protected override double Schedule()
    {
        var profile = Large ? SummonProfiles.Data.TDragon1 : Small ? SummonProfiles.Data.TDragon3 : SummonProfiles.Data.TDragon2;
        var path = profile.Facing[Cast.Team];
        Charge(profile.Charge);
        // 0x644fcf selects the rear rank of the target column, then advances 230 px.
        var rear = Cast.Primary + (Cast.TargetRow == 0 ? BattleLayout.RowStep * (Cast.Team == 0 ? -1 : 1) * Cast.Scale : Vector2.Zero);
        var anchor = Small ? Cast.Primary - (Cast.Forward * 130).Round() * Cast.Scale
            : Large ? (Cast.Team == 1 ? Cast.Field(211, 342) : Cast.RankCenter(1, 0) + new Vector2(60, -30) * Cast.Scale - (Cast.Forward * 100).Round() * Cast.Scale)
            : rear - (Cast.Forward * 230).Round() * Cast.Scale;
        var opening = Cast.Strip(profile.Opening);
        Emit(opening, anchor, 0);
        var at = (Small ? 1 : 3) * opening.Interval / 1000.0;
        ReleaseSound = at;
        Emit(Cast.Strip(profile.Portal), anchor, at);
        double Segment(PositionedStrip part, double start) => Emit(Cast.Strip(part.Sprite) with { X = part.X, Y = part.Y }, anchor, start);
        // Slot 3 is replaced only after its previous strip ends. The seventh
        // segment starts the lift; states 10, 11 and 12 repeat the closing strip.
        foreach (var part in path.Segments[..6]) at += Segment(part, at);
        var hit = at;
        FollowSound = hit;
        at += Segment(path.Segments[6], at);
        var last = path.Segments[7];
        foreach (var interval in Large ? new[] { 250, 200, 150 } : Small ? new[] { 200, 150, 100 } : new[] { 100, 100, 100 })
            at += Emit(Cast.Strip(last.Sprite) with { X = last.X, Y = last.Y, Interval = interval }, anchor, at);
        var burst = Large ? Cast.Field(path.BurstX, path.BurstY) : anchor + new Vector2(path.BurstX, path.BurstY) * Cast.Scale;
        Emit(Cast.Strip(profile.Burst), burst, hit, at - hit);
        FinishAt = Math.Max(at, hit + 0.85);
        return hit;
    }

    protected override void Update()
    {
        if (Elapsed < HitAt) return;
        for (var i = 0; i < _heights.Length; i++)
        {
            var height = Math.Min(_heights[i], (float)(Elapsed - HitAt) * 150);
            var target = Cast.Views[i];
            if (!WasHit(target)) continue;
            var descent = Mathf.SmoothStep(0, 1, (float)((FinishAt - Elapsed) / 0.35));
            target.SkillMotion.Position = target.Alive ? Vector2.Up * height * descent * Cast.Scale : Vector2.Zero;
        }
    }
}
