namespace Qhlc.Game;

/// <summary>在多层动画结束时触发本次效果。</summary>
internal class DarkMindPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        // 0x66f824 splits the 1200ms window into three sound thresholds.
        const int durationMs = 1200;
        FinishAt = durationMs / 1000.0;
        PlayImpactSound = false;
        for (var i = 1; i <= 3; i++) RepeatedSounds.Add(i * (durationMs / 3) / 1000.0);
        var aura = Cast.Strip(10540);
        foreach (var target in Cast.Targets)
        {
            var farSide = target.X < 0;
            Emit(aura with { X = 5, Y = farSide ? 30 : 13 }, target, 0, FinishAt);
        }
        return FinishAt;
    }
}
