namespace Qhlc.Game;

/// <summary>按配置播放图条及投射物，供无需专用时间轴的技能复用。</summary>
internal class StripPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var hit = Cast.Player.ScheduleStrips(Cast.Program, Cast.Skill, Cast.Caster,
            Cast.Targets, Cast.Team, Cast.Contact, Cast.StrikeSeconds);
        ReleaseSound = Cast.Program.Style switch
        {
            "arrow" => Cast.Program.Spawns[1].At / 1000.0,
            "TPhoenixRabid" => 0,
            "TVoodoo" => Cast.Player.FirstFlightStart(),
            _ => null
        };
        return hit;
    }
}
