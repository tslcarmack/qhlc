using Godot;

namespace Qhlc.Game;

/// <summary>割天裂魂斧（10028）：敌方单体，造成伤害。</summary>
/// <remarks>TSpiritAxe 0x66d48c..0x66ddcc：两段出列后双斧往返，三次 WA0068.wav，三次受击共用一次结算。首段出列点采用项目施法位。</remarks>
internal sealed class Skill10028(SkillContext cast) : SkillPlayback(cast)
{
    private Vector2 _middle, _throwAt;
    private double _turn, _launch;
    private bool _struck;

    protected override double Schedule()
    {
        var left = Cast.Team == 0;
        _middle = Cast.Forward * -50 * Cast.Scale;
        _throwAt = Cast.Primary + new Vector2(200, 110) * (left ? 1 : -1) * Cast.Scale;
        _turn = Cast.Home.DistanceTo(_middle) / (420 * Cast.Scale);
        _launch = _turn + _middle.DistanceTo(_throwAt) / (420 * Cast.Scale);
        var leap = Cast.Strip(10283) with { X = 5 };
        Emit(leap, Cast.Home, 0);
        Emit(leap, _middle, _turn);
        ReleaseSound = _launch;
        var axe = Cast.Strip(10545);
        var hit = Fly(axe, _throwAt, Cast.Primary, _launch);
        Strike(hit, Cast.Forward * 20);
        var far = Cast.Primary + Vector2.Right * (left ? -100 : 110) * Cast.Scale;
        var lower = Vector2.Down * 30 * Cast.Scale;
        var outward = Fly(axe, Cast.Primary, far, hit);
        var lowerArrival = Fly(axe, _throwAt + lower, Cast.Primary + lower, hit);
        RepeatedSounds.Add(outward);
        var second = Fly(axe with { Bottom = left ? 0 : 60 }, far, Cast.Primary, outward);
        Strike(second, -Cast.Forward * 20);
        Fly(axe with { PixelsPerMs = 0.75 }, Cast.Primary, _throwAt, second);
        // 0x66dbad 从槽 1 切到槽 3：下斧到达即可继续，上斧同时飞回施法者。
        var third = Fly(axe with { Bottom = left ? 0 : 60 }, far + lower, Cast.Primary + lower, Math.Max(second, lowerArrival));
        Strike(third, Cast.Forward * 35, true);
        FinishAt = Math.Max(FinishAt, Fly(axe with { PixelsPerMs = 0.33 }, Cast.Primary + lower, _throwAt + lower, third));
        return hit;
    }

    private void Strike(double at, Vector2 push, bool last = false)
    {
        React(at, last ? 0.62 : 0.13, push, last ? 30 : 8, fall: last);
        Emit(Cast.Strip(10000) with { Bottom = Random.Shared.Next(50) }, Cast.Primary, at);
        Emit(Cast.Strip(10438) with { Bottom = Random.Shared.Next(50), Y = 60 }, Cast.Primary, at);
    }

    protected override void Update()
    {
        if (Cast.Actor is { } actor)
        {
            if (Elapsed < _turn) actor.Position = Cast.Home.Lerp(_middle, (float)(Elapsed / _turn));
            else if (Elapsed < _launch) actor.Position = _middle.Lerp(_throwAt, (float)((Elapsed - _turn) / (_launch - _turn)));
            else if (!_struck)
            {
                _struck = true;
                actor.Position = _throwAt;
                actor.RestartStrike(false, 0.3);
            }
        }
    }
}
