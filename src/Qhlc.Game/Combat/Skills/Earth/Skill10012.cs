using Godot;

namespace Qhlc.Game;

/// <summary>天崩地裂（10012）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>TDoom 0x625dfa..0x6265b6：起落石时响 WB0011.wav，三处落石、两道裂缝、延时击倒。</remarks>
internal sealed class Skill10012(SkillContext cast) : EarthFormationPlayback(cast)
{
    protected override double StaggerSeconds => 0.5;

    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        const double release = 0.8, landing = release + 0.15, hit = landing + 0.5 + 1;
        PlayImpactSound = false;
        ReleaseSound = release;
        foreach (var (column, offset) in new[] { (0, 10), (2, -40), (4, 30) })
        {
            var point = Cell(column, offset);
            Fly(Cast.Strip(10057), point + Vector2.Up * 150 * Cast.Scale, point, release);
            Emit(Cast.Strip(10016), point, landing);
            Emit(Cast.Strip(10008), point, landing);
        }
        foreach (var (column, offset) in new[] { (1, 90), (3, 80) })
        {
            var point = Cell(column, offset, 1);
            Emit(Cast.Strip(10103), point, landing);
            Emit(Cast.Strip(10121), point, hit);
        }
        FinishAt = hit + StaggerSeconds + 0.7;
        return hit;
    }
}
