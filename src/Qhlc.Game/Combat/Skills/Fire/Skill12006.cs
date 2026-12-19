using Godot;

namespace Qhlc.Game;

/// <summary>會心一擊（12006）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 从原位跃至目标身前 50 像素，落地挥击。命中时在目标处播放四帧火花与一次打击声，收招后跃回原位。
/// 原表现类：TBestHit。音效：WB0010.wav。
/// </remarks>
internal sealed class Skill12006(SkillContext cast) : SkillPlayback(cast)
{
    private Vector2 _near;
    private double _travel, _returnAt;
    private Sprite2D? _shadow;
    private bool _striking, _returning;

    protected override double Schedule()
    {
        _near = Cast.Primary - (Cast.Forward * 50).Round() * Cast.Scale;
        _travel = Math.Max(0.001, Cast.Home.DistanceTo(_near) / (520 * Cast.Scale));
        _shadow = Cast.Player.LandingShadow(Cast.Home);
        var hit = _travel + Cast.StrikeSeconds;
        var flash = Emit(Cast.Strip(10000) with { Y = Random.Shared.Next(50) }, Cast.Primary, hit);
        var strike = Cast.Actor?.PoseDuration(BattlePose.Strike) ?? 0;
        _returnAt = Math.Max(hit + flash, _travel + strike);
        FinishAt = _returnAt + _travel;
        return hit;
    }

    protected override void Update()
    {
        var back = Elapsed >= _returnAt;
        var jumping = Elapsed < _travel || back;
        var t = (float)Math.Clamp((back ? Elapsed - _returnAt : Elapsed) / _travel, 0, 1);
        var ground = back ? _near.Lerp(Cast.Home, t) : Cast.Home.Lerp(_near, t);
        if (_shadow != null)
        {
            _shadow.Visible = jumping;
            _shadow.Position = ground + Vector2.Down * (40 - _shadow.Texture.GetHeight() * 0.5f) * Cast.Scale;
        }
        if (Cast.Actor is not { } actor) return;
        if (back && !_returning)
        {
            actor.PlayAction(BattlePose.Airborne, FinishAt - Elapsed);
            _returning = true;
        }
        else if (!jumping && !_striking)
        {
            actor.RestartStrike(false, _returnAt - Elapsed);
            _striking = true;
        }
        actor.Position = jumping ? ground + Vector2.Up * BattleFxPlayer.ArcHeight(t) * Cast.Scale : _near;
    }

    internal override void Cleanup()
    {
        if (GodotObject.IsInstanceValid(_shadow)) _shadow!.Visible = false;
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
