namespace Qhlc.Game;

/// <summary>按凤凰规格选择冲锋参数，定义波次与命中时刻。</summary>
internal class PhoenixPlayback(SkillContext cast) : RushPlayback(cast, cast.Program.Style switch
{
    "TPhoenix1" => SummonProfiles.Data.TPhoenix1,
    "TPhoenix3" => SummonProfiles.Data.TPhoenix3,
    _ => SummonProfiles.Data.TPhoenix2
})
{
    // 0x647aba advances the lane counter every 222 ms, independently of flight.
    protected override double WaveTime(double launch, double arrival, int step) => launch + step * 0.222;
    protected override double ImpactTime(double launch, double arrival) => WaveTime(launch, arrival, 4);
}
