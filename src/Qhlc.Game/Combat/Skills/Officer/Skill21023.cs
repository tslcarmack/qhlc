using Godot;

namespace Qhlc.Game;

/// <summary>蒼天已死黃天當立（21023）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 三层天幕按第三、第三、第七帧衔接，双风声间隔五十毫秒，最后全场变色。
/// 对照 THeavenDeadYellowSupersed。声音调用：WA0060.WAV、WA0059.WAV、WA0080.WAV。
/// </remarks>
internal sealed class Skill21023(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ReleaseSound = 0;
        Show(Center, 0, 10731);
        Show(Center, 0.24, 10732);
        Show(Center, 0.45, 10733);
        const double storm = 0.45 + 7 * 0.08 + 0.1;
        Show(Center, storm, 10712);
        FollowSounds.AddRange([storm, storm + 0.05]);
        var hit = storm + 0.05;
        Show(Center, hit, 10719);
        React(hit, 0.8, Cast.Forward * 36, 32, true);
        return hit;
    }
}
