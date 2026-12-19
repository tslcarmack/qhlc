namespace Qhlc.Game;

/// <summary>地系剑招的命中阶段，位移由跳斩基类处理。</summary>
internal class EarthSwordPlayback(SkillContext cast) : EarthLeapPlayback(cast)
{
    protected override double ScheduleStrike(double hit)
    {
        // 0x650213 and 0x65033a arm the next group, not the next bitmap.
        void Wave(double at, int crackX, int crackBottom, int x, int bladeBottom, int debrisBottom, int first)
        {
            Emit(Cast.Strip(10010) with { X = crackX, Bottom = crackBottom }, Cast.Primary, at);
            Emit(Cast.Strip(10267) with { X = x, Bottom = bladeBottom }, Cast.Primary, at);
            Emit(Cast.Strip(10008) with { X = x, Bottom = debrisBottom, First = first }, Cast.Primary, at);
        }
        Wave(hit, -25, 60, -15, 30, 70, 6);
        Wave(hit + 0.08, 30, 60, 20, 40, 60, 7);
        Wave(hit + 0.16, 10, 35, 10, 25, 35, 6);
        PlayImpactSound = false;
        ReleaseSound = hit;
        RepeatedSounds.Add(hit + 0.16);
        return hit + 0.16 + 0.5;
    }
}
