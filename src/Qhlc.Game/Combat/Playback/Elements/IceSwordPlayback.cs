using Godot;

namespace Qhlc.Game;

/// <summary>按顺序安排冰剑的多段命中图层。</summary>
internal class IceSwordPlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        var path = target - Cast.Caster;
        var length = path.Length() / Cast.Scale;
        var direction = path.Normalized() * Cast.Scale;
        var variant = Random.Shared.Next(2);
        var step = Cast.Strip(10013).Interval / 1000.0;
        var fragments = Cast.Strip(10019);
        // Slot +0x5c alternates L10013/14 on the first frame of each new segment.
        var distance = 60f;
        var at = start;
        while (true)
        {
            var last = distance >= length;
            var point = last ? target : Cast.Caster + direction * distance;
            Emit(Cast.Strip(10013 + variant), point, at);
            if (distance > 60 || last) Emit(fragments, point, at);
            if (last) return at;
            distance += 80;
            variant ^= 1;
            at += step;
        }
    }
}
