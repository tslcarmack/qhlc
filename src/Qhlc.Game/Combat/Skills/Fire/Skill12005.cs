using Godot;

namespace Qhlc.Game;

/// <summary>火輪（12005）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 由原位随火轮跃向对手，轮身按阵营选帧，尾焰从身后追入。轮身抵达时播放爆炎和命中音，人物回位。
/// 原表现类：TFWheel。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12005(SkillContext cast) : SkillPlayback(cast)
{
    private Vector2 _landing;
    private Sprite2D? _shadow;

    protected override double Schedule()
    {
        var height = Cast.Views.Count > 0 ? Cast.Views[0].SpriteHeight : 0;
        _landing = height > 0 ? Cast.Primary + Vector2.Up * (height - 20) * Cast.Scale : Cast.Primary;
        var hit = Math.Max(0.001, Cast.Home.DistanceTo(_landing) / (720 * Cast.Scale));
        var wheel = Cast.Strip(10041);
        if (Cast.Team != 0) wheel = wheel with { First = 16, Last = 32 };
        Cast.Player.AddParticle(wheel, _landing, 0, Cast.Home, hit, scale: Cast.Scale);
        var trail = Cast.Home + Vector2.One * (Cast.Team == 0 ? 40 : -40) * Cast.Scale;
        Cast.Player.AddParticle(Cast.Strip(10040), _landing, 0, trail, hit, scale: Cast.Scale);
        var burst = Emit(Cast.Strip(10098), Cast.Primary, hit);
        FinishAt = hit + Math.Max(hit, burst);
        if (Cast.Player.NamedTexture("Shadow.bmp") is { } texture)
        {
            _shadow = new Sprite2D { Texture = texture, ZIndex = -2, Position = Cast.Home, Scale = Vector2.One * Cast.Scale };
            Cast.Player.AddChild(_shadow);
        }
        return hit;
    }

    protected override void Update()
    {
        var t = (float)Math.Clamp(Elapsed / HitAt, 0, 1);
        if (_shadow != null)
        {
            _shadow.Visible = Elapsed < HitAt;
            _shadow.Position = Cast.Home.Lerp(Cast.Primary, t);
        }
        if (Cast.Actor is not { } actor) return;
        var back = (float)Math.Clamp((Elapsed - HitAt) / HitAt, 0, 1);
        actor.Position = Elapsed < HitAt ? Cast.Home.Lerp(_landing, t) : _landing.Lerp(Cast.Home, back);
    }

    internal override void Cleanup()
    {
        if (GodotObject.IsInstanceValid(_shadow)) _shadow!.QueueFree();
        if (Cast.Actor is { } actor && GodotObject.IsInstanceValid(actor)) actor.Position = Cast.Home;
        base.Cleanup();
    }
}
