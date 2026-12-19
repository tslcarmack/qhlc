using Godot;

namespace Qhlc.Game;

/// <summary>橫掃千軍（10024）：横扫敌方选中排的最多五名目标。</summary>
/// <remarks>THorizontalCrush 0x653da5..0x6542c2：三道横扫沿四点轨迹落下、横穿、出场，三段 WA0066.wav。</remarks>
internal sealed class Skill10024(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        // 0x7385b0/0x7385f0 是四排在 800x600 战场中的轨迹表。
        var row = Cast.Team == 0 ? 1 - Cast.TargetRow : 2 + Cast.TargetRow;
        var (x, y, endX, endY) = row switch
        {
            0 => (350, 180, 29, 350),
            1 => (430, 254, 120, 367),
            2 => (700, 350, 350, 489),
            _ => (764, 365, 430, 570)
        };
        var sweep = Cast.Strip(10308);
        var first = Cast.Field(x, y);
        var last = Cast.Field(endX, endY);
        var land = 0.0;
        for (var i = 1; i <= 3; i++) land = Fly(sweep, Cast.Field(x, -30 * i), first, 0.5);
        foreach (var offset in new[] { new Vector2(-65, 0), new Vector2(-40, -35), new Vector2(-40, -70) })
            Emit(sweep with { Mode = 2 }, first + offset * Cast.Scale, land);
        var dust = Cast.Strip(10016);
        var rng = Random.Shared;
        for (var i = 0; i < 10; i++)
            Emit(dust with { Bottom = 30, X = rng.Next(60) - rng.Next(60), Y = rng.Next(30) - rng.Next(60) }, first, land);
        ReleaseSound = land;
        var hit = land + 0.04;
        var exit = 0.0;
        for (var i = 1; i <= 3; i++) exit = Fly(sweep, Cast.Field(x - 65 * i, y + 35 * i), last, hit);
        foreach (var target in Cast.Targets)
        {
            Emit(Cast.Strip(10010) with { X = 6 }, target, hit);
            Emit(dust, target, hit);
        }
        RepeatedSounds.Add(exit);
        React(hit, 0.65, (last - first).Normalized() * 48, 20, fall: true);
        for (var i = 1; i <= 3; i++) Fly(sweep, Cast.Field(endX, endY + 30 * i), Cast.Field(endX, 600), exit);
        FinishAt = exit + 0.8;
        return hit;
    }
}
