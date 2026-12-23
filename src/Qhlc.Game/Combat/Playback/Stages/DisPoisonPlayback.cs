using Godot;

namespace Qhlc.Game;

/// <summary>解除中毒的施法和目标反馈。</summary>
internal class DisPoisonPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10079) with { X = 5 }, Cast.Caster, 0);
        const double start = 0.8;
        // 0x635bcf allocates slots 2..9 with independent intervals and endpoints.
        var mote = Cast.Strip(10049);
        foreach (var target in Cast.Targets)
            for (var i = 0; i < 8; i++)
            {
                var end = target + Vector2.Right * Random.Shared.Next(-80, 80) * Cast.Scale;
                Fly(mote with { Interval = Random.Shared.Next(50, 150) }, target, end, start);
            }
        FinishAt = start + 0.8;
        return start;
    }
}
