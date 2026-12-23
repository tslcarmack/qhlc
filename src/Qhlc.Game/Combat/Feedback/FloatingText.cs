using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>在目标上方显示伤害、恢复或状态文字，同一目标的多条反馈错开显示。</summary>
internal sealed class FloatingText : IHitFeedback
{
    public void Play(BattleActorView target, BattleHit hit, int index)
    {
        var color = hit.Kind switch
        {
            HitKind.Heal or HitKind.Revive => Colors.SpringGreen,
            HitKind.Sp => hit.SpDelta > 0 ? Colors.DeepSkyBlue : Colors.Plum,
            HitKind.Block or HitKind.Removed => Colors.White,
            HitKind.Periodic => Colors.GreenYellow,
            HitKind.Reflect => Colors.OrangeRed,
            _ => hit.Critical ? Colors.Orange : Colors.Gold,
        };
        var label = new Label
        {
            Text = hit.Text,
            Position = new(-110, -86 + 18 * index),
            Size = new(220, 32),
            HorizontalAlignment = HorizontalAlignment.Center,
            ZIndex = 5,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        label.AddThemeFontSizeOverride("font_size", hit.Critical ? 26 : hit.Kind == HitKind.Inspect ? 15 : 21);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 5);
        target.AddChild(label);
        var tween = label.CreateTween();
        tween.TweenProperty(label, "modulate", Colors.White, 0.04);
        tween.TweenProperty(label, "position:y", label.Position.Y - 64, 0.6);
        tween.Parallel().TweenProperty(label, "modulate:a", 0f, 0.28).SetDelay(0.32);
        tween.TweenCallback(Callable.From(label.QueueFree));
    }
}
