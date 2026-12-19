namespace Qhlc.Game;

/// <summary>結界（10010）：友方单体，为目标施加护盾。</summary>
/// <remarks>TBoundary（0x629a56）：槽 9 按目标朝向偏移，第 24 帧交给常驻罩体。形成音借用 WB0016。</remarks>
internal sealed class Skill10010(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var dome = Cast.Strip(BattleFxPlayer.Boundary);
        Emit(dome with { X = Cast.Team == 0 ? 5 : 0 }, Cast.Primary, 0);
        return 24 * dome.Interval / 1000.0;
    }
}
