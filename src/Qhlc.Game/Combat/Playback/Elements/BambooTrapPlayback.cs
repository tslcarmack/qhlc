using Godot;

namespace Qhlc.Game;

/// <summary>竹陷阱的目标图层和触发时刻。</summary>
internal class BambooTrapPlayback(SkillContext cast) : ElementPlayback(cast)
{
    private double _start, _tick;
    private Vector2 _first, _second;
    private readonly float[] _heights = new float[3];
    private int _leg = -1;

    protected override double Release(Vector2 target, double start)
    {
        var trap = Cast.Strip(10021);
        var dust = Cast.Strip(10016);
        var spark = Cast.Strip(10010);
        _start = start;
        // 原程序的两个目标点固定；按实测反馈在落脚点附近取样，整次跳跃共用一次随机结果。
        var rng = Random.Shared;
        _first = new Vector2(-30 + rng.Next(-12, 11), -35 + rng.Next(-9, 10));
        _second = new Vector2(40 + rng.Next(-12, 13), rng.Next(-10, 9));
        _heights[0] = rng.Next(17, 31);
        _heights[1] = rng.Next(36, 60);
        _heights[2] = rng.Next(18, 34);
        var tick = _tick = trap.Interval / 1000.0;
        Emit(trap with { X = -15 }, target, start);
        Emit(spark with { X = 5, Y = 10 }, target, start);
        // 第十帧复用槽 7，不能让第一团尘土继续叠在第三团上。
        Emit(dust with { X = 10, Y = 20 }, target, start + tick, 9 * tick);
        Emit(dust with { X = -25, Y = 5 }, target, start + 4 * tick);
        Emit(spark with { X = -18, Y = 7 }, target, start + 4 * tick);
        var hit = start + 10 * tick;
        Emit(dust with { X = 40, Y = 30, Interval = 30 }, target, hit);
        Emit(spark with { X = -5, Y = 10, Interval = 30 }, target, hit);
        return hit;
    }

    /// <summary>三个目的地都相对原阵位。按帧门限采样，低帧率下也能准确归位。</summary>
    protected override void Update()
    {
        if (Cast.Views.Count == 0 || Elapsed < _start + _tick) return;
        // TBambooTrap 0x692664、0x692761、0x69285a。用帧门限而非逐帧随机数控制起落。
        var target = Cast.Views[0];
        var frame = (Elapsed - _start) / _tick;
        var (leg, from, to, gate, duration) = frame < 4 ? (0, Vector2.Zero, _first, 1, 3) :
            frame < 10 ? (1, _first, _second, 4, 6) : (2, _second, Vector2.Zero, 10, 4);
        var t = (float)Math.Clamp((frame - gate) / duration, 0, 1);
        if (_leg != leg && leg < 2) target.PlayAction(BattlePose.Airborne, (1 - t) * duration * _tick);
        _leg = leg;
        target.SkillMotion.Position = (from.Lerp(to, t) + Vector2.Up * (4 * _heights[leg] * t * (1 - t))) * Cast.Scale;
    }
}
