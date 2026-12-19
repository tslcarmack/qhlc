namespace Qhlc.Game;

/// <summary>复用跳斩动作，在到达目标时安排草木图层。</summary>
internal class GrassTreePlayback(SkillContext cast) : LeapStrikePlayback(cast)
{
    protected override double ScheduleStrike(double hit)
    {
        // 0x63264e..0x6327a0: three cracks and both teeth share a single hit.
        var crack = Cast.Strip(10010);
        Emit(crack with { X = 10 }, Cast.Primary, hit);
        Emit(crack with { X = -25, Bottom = 60 }, Cast.Primary, hit);
        Emit(crack with { X = 30, Bottom = 60 }, Cast.Primary, hit);
        Emit(Cast.Strip(10085) with { X = 10, Y = -5 }, Cast.Primary, hit);
        Emit(Cast.Strip(10086), Cast.Primary, hit);
        return hit + 0.2;
    }
}
