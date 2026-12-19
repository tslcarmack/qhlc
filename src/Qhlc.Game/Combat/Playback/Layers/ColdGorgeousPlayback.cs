using Godot;

namespace Qhlc.Game;

/// <summary>以第七帧为命中节点安排多层动画。</summary>
internal class ColdGorgeousPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        var charge = Cast.Strip(10003);
        foreach (var bottom in new[] { 30, 50, 10 }) Emit(charge with { Bottom = bottom }, Cast.Caster, 0);
        var left = Cast.Team == 0;
        var body = Cast.Strip(left ? 10754 : 10756);
        var blade = Cast.Strip(left ? 10753 : 10755);
        var offset = Vector2.Right * (left ? -50 : 50) * Cast.Scale;
        var from = Cast.Caster + offset;
        var to = Cast.Primary + offset;
        var tick = charge.Interval / 1000.0;
        Emit(body, from, 2 * tick, 7 * tick);
        var arrival = Fly(body with { Mode = 4, First = 1, Last = 1, PixelsPerMs = 0.6 }, from, to, 9 * tick);
        var swing = body with { First = 2, Mode = 2, Interval = 170, Bottom = left ? 60 : 75 };
        var end = arrival + Emit(swing, to, arrival);
        Emit(blade, to, arrival);
        Emit(Cast.Strip(10419) with { X = 8 }, Cast.Primary, arrival);
        // Slot +0x2c advances the three audible hits and the silent finisher.
        double Frame(int index) => arrival + index * blade.Interval / 1000.0;
        foreach (var index in new[] { 2, 4, 6 })
        {
            var at = Frame(index);
            RepeatedSounds.Add(at);
            var y = Random.Shared.Next(20) - Random.Shared.Next(20);
            Emit(Cast.Strip(10000) with { X = 5, Y = y }, Cast.Primary, at);
        }
        Emit(Cast.Strip(10020) with { X = 8 }, Cast.Primary, Frame(2));
        Emit(Cast.Strip(10757) with { X = 5 }, Cast.Primary, Frame(7));
        Emit(body with { Interval = 180, Bottom = swing.Bottom }, to, end);
        return Frame(7);
    }
}
