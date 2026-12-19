namespace Qhlc.Game;

/// <summary>按传入的毫秒延迟与持续时间安排目标图层。</summary>
internal class TimedTargetPlayback(SkillContext cast, int delayMs, int sustainMs = 0,
    int sealX = 0, int targetX = 0, int targetY = 0, bool sequential = false, bool repeatSound = false) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var start = delayMs / 1000.0;
        var layers = Cast.Program.Spawns;
        Emit(layers[0] with { X = sealX }, Cast.Caster, 0);
        var at = start;
        foreach (var layer in layers.Skip(1))
        {
            var duration = 0.0;
            foreach (var target in Cast.Targets)
                duration = Emit(layer with { X = layer.X + targetX, Y = layer.Y + targetY }, target, at, sustainMs / 1000.0);
            if (repeatSound && at > start) ImpactSounds.Add(at);
            if (sequential) at += duration;
        }
        if (Cast.Program.Style == "TWildFightSoul")
        {
            ReleaseSound = start;
            PlayImpactSound = false;
        }
        return start;
    }
}
