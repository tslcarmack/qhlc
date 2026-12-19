namespace Qhlc.Game;

/// <summary>滾石（10007）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 滚石带着尘土沿选中纵列从前排滚向后排，穿过队列时结算。
/// TRollStone 命中 WB0011.wav，另按听感在滚动开始时叠加地震声 WB0020.WAV。
/// </remarks>
internal sealed class Skill10007(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        var stone = Cast.Strip(Cast.Team == 0 ? 10057 : 10058);
        var axis = BattleLayout.RowStep.Normalized() * (Cast.Team == 0 ? -1 : 1);
        var front = Cast.Targets.MinBy(t => t.Dot(axis));
        var back = Cast.Targets.MaxBy(t => t.Dot(axis));
        if (front != back) axis = (back - front).Normalized();
        // 起点沿选中列投影，保证点后排时也穿过前排。尘土抵达主目标时发声并结算。
        var approach = Math.Max(10 * Cast.Scale, (front - Cast.Caster).Dot(axis) - 10 * Cast.Scale);
        var start = front - axis * approach;
        ReleaseSound = 0.8;
        Fly(stone, start, back + axis * 100 * Cast.Scale, 0.8);
        return Fly(Cast.Strip(10016), start, Cast.Primary, 0.8);
    }
}
