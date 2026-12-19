using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>根据命中类型触发目标的身体动作。</summary>
internal sealed class BodyFeedback : IHitFeedback
{
    public void Play(BattleActorView target, BattleHit hit, int index)
    {
        var body = target.Body;
        if (hit.Amount > 0) target.PlayAction(BattlePose.Hurt, 0.26);
        if (hit.Amount == 0 && hit.Kind != HitKind.Block) return;
        var tween = target.CreateTween();
        var tint = hit.Amount < 0 ? Colors.SpringGreen : hit.Kind == HitKind.Block ? Colors.SkyBlue : Colors.Tomato;
        tween.TweenProperty(body, "modulate", tint, 0.04);
        tween.TweenProperty(body, "modulate", Colors.White, 0.22);
        if (hit.Amount > 0)
        {
            var recoil = new Vector2(target.Home.X < 0 ? -1 : 1, -0.3f) * (hit.Critical ? 14 : 7);
            var kick = target.CreateTween();
            kick.TweenProperty(body, "position", recoil, 0.06);
            kick.TweenProperty(body, "position", Vector2.Zero, 0.14);
        }
    }
}
