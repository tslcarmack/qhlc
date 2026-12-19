namespace Qhlc.Game;

/// <summary>肉搏（10000）：敌方单体，造成伤害。</summary>
/// <remarks>THandFight 0x6252b3..0x625388：命中响 WB0011.wav，随机选择长短两种打击帧。暴击分支暂无对应预览值。</remarks>
internal sealed class Skill10000(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var rng = Random.Shared;
        var spark = Cast.Strip(10040) with { X = rng.Next(60) - 5, Y = rng.Next(60) - 10 };
        if (rng.Next(2) == 1) spark = spark with { Last = 4, Interval = 50 };
        Emit(spark, Cast.Primary, Cast.StrikeSeconds);
        return Cast.StrikeSeconds;
    }
}
