namespace Qhlc.Game;

/// <summary>根据阵营和召唤规格选取主体图层并安排落点。</summary>
internal class RockyPlayback(SkillContext cast) : SummonPlayback(cast)
{
    protected override double Schedule()
    {
        Charge([10165, 10170]);
        var body = Cast.Program.Style switch
        {
            "TRocky1" => Cast.Team == 0 ? 10235 : 10226,
            "TRocky2" => Cast.Team == 0 ? 10241 : 10232,
            _ => Cast.Team == 0 ? 10238 : 10229
        };
        var front = Cast.Primary - BattleLayout.RowStep * (Cast.Team == 0 ? -1 : 1) * Cast.TargetRow * Cast.Scale;
        var anchor = front - (Cast.Forward * 100).Round() * Cast.Scale;
        var rise = Cast.Strip(body);
        var ready = Cast.Strip(body + 1);
        var slam = Cast.Strip(body + 2);
        var at = Emit(rise, anchor, 0);
        at += Emit(ready, anchor, at);
        at += Emit(slam, anchor, at);
        var hit = at;
        at += Emit(slam with { First = 4, Last = 1 }, anchor, at);
        at += Emit(slam with { First = Large ? 2 : 1 }, anchor, at);
        at += Emit(ready with { Interval = Small || Large ? 150 : 100 }, anchor, at);
        var ground = Cast.Primary - (Cast.Forward * 120).Round() * Cast.Scale;
        var dust = Cast.Strip(10016);
        var crack = Cast.Strip(10171);
        if (Small)
        {
            Emit(dust, ground, hit);
            Emit(crack with { Last = 2, Bottom = 106 }, ground, hit, at - hit);
        }
        else if (Large)
        {
            foreach (var first in new[] { 1, 3, 5 }) Emit(dust with { First = first }, ground, hit);
            Emit(crack with { Last = 2 }, ground, hit, at - hit);
        }
        else
        {
            var left = Cast.Team == 0;
            Emit(dust with { X = left ? 22 : 47 }, ground, hit);
            Emit(crack with { X = left ? 28 : 53, Y = -39, Last = 2, Bottom = left ? 80 : 172 }, ground, hit, at - hit);
            Emit(dust with { X = left ? -62 : 35, Y = left ? -25 : 0, Bottom = 80 }, ground, hit);
            Emit(crack with { X = left ? -62 : 21, Y = left ? -39 : 0, Last = 2, Bottom = 141 }, ground, hit, at - hit);
        }
        FinishAt = at;
        return hit;
    }
}
