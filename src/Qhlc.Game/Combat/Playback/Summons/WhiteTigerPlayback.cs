namespace Qhlc.Game;

/// <summary>按白虎规格选择冲锋参数，定义波次与命中时刻。</summary>
internal class WhiteTigerPlayback(SkillContext cast) : RushPlayback(cast, cast.Program.Style switch
{
    "TWTiger1" => SummonProfiles.Data.TWTiger1,
    "TWTiger3" => SummonProfiles.Data.TWTiger3,
    _ => SummonProfiles.Data.TWTiger2
})
{
    // 0x689885 gates the counter on arrival, then advances once per update.
    protected override double WaveTime(double launch, double arrival, int step) => arrival + (step - 1) / 30.0;
    protected override double ImpactTime(double launch, double arrival) => WaveTime(launch, arrival, 4);
}
