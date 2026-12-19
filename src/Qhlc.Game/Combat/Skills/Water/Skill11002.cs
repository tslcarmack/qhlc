namespace Qhlc.Game;

/// <summary>冰牆（11002）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 水阵结束后，墙体和冰屑在友方阵位同时出现。两层均到末帧时保留墙体，施法者回位不移动冰墙。
/// 原表现类：TIceWall。成墙阶段无独立打击音。
/// </remarks>
internal sealed class Skill11002(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        PlayImpactSound = false;
        var start = Emit(Cast.Strip(10070), Cast.Caster, 0);
        var anchor = Cast.Views.Count > 0 ? Cast.Views[0].Home : Cast.Primary;
        var shift = BattleFxPlayer.WallShift(Cast.Team) * Cast.Scale;
        var wall = Cast.Strip(BattleFxPlayer.Wall);
        var shards = Cast.Strip(10019);
        // The two zero-based frame gates are 7 and 14. Hold the wall's last cell
        // until the shards reach theirs, without restarting the strip.
        var ready = Math.Max((wall.Frames - 1) * wall.Interval, (shards.Frames - 1) * shards.Interval) / 1000.0;
        var last = (wall.Frames - 1) * wall.Interval / 1000.0;
        Cast.Player.AddParticle(wall, anchor, start, shift: shift, hold: last, scale: Cast.Scale);
        if (ready > last)
            Cast.Player.AddParticle(wall with { First = wall.Frames }, anchor, start + last,
                shift: shift, hold: ready - last, scale: Cast.Scale);
        Cast.Player.AddParticle(shards, anchor, start, shift: shift, scale: Cast.Scale);
        return start + ready;
    }
}
