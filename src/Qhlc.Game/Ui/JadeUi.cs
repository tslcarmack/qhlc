using Godot;
using Qhlc.Player.Public;

namespace Qhlc.Game;

/// <summary>汉阙的视觉语汇。剧情界面统一从这里取得字体、系色、材质与可交互控件。</summary>
internal static class JadeUi
{
    internal const string Ink = "152428";
    internal const string Gold = "e8c587";
    internal const string Ivory = "fff2d8";
    internal const string Muted = "b8c4ba";
    internal const string Red = "a13624";
    internal const string Jade = "357469";
    private static readonly SystemFont Body = new() { FontNames = ["KaiTi", "楷体", "Kaiti SC", "Noto Serif CJK SC", "SimSun"] };
    private static readonly SystemFont Title = new() { FontNames = ["STXingkai", "华文行楷", "KaiTi", "Kaiti SC", "Noto Serif CJK SC"] };

    internal static (string Title, string Color) Element(HeroElement element) => element switch
    {
        HeroElement.Earth => ("地", "efbb65"),
        HeroElement.Water => ("水", "78cce7"),
        HeroElement.Fire => ("火", "ff8261"),
        HeroElement.Wind => ("风", "90d8a0"),
        _ => throw new ArgumentOutOfRangeException(nameof(element))
    };

    internal static Texture2D Art(string name) => GD.Load<Texture2D>($"res://assets/images/ui/ink/{name}.png");

    internal static TextureRect Motif(Node parent, string name, int x, int y, int w, int h, string tint = "ffffff")
    {
        var view = new TextureRect
        {
            Texture = Art(name),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Position = new(x, y),
            Size = new(w, h),
            Modulate = new Color(tint),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(view);
        return view;
    }

    internal static StyleBoxFlat Box(string fill, string edge = "00000000")
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(edge) };
        box.SetBorderWidthAll(1);
        return box;
    }

    internal static StyleBoxTexture Brush(string tint) => new() { Texture = Art("brush"), ModulateColor = new Color(tint) };

    internal static void Rule(Node parent, int x, int y, int width, string color = "e5c17866", int height = 1)
    {
        parent.AddChild(new ColorRect
        {
            Color = new Color(color),
            Position = new(x, y),
            Size = new(width, height),
            MouseFilter = Control.MouseFilterEnum.Ignore
        });
    }

    /// <summary>漆面只包裹独立弹窗。边角保持原始尺寸，避免长宽不同的窗口拉伸纹样。</summary>
    internal static Panel Sheet(Node parent, string name, Vector2 size)
    {
        var panel = new Panel { Name = name, Size = size };
        RevealOnOpen(panel);
        panel.AddThemeStyleboxOverride("panel", new StyleBoxTexture { Texture = Art("lacquer") });
        parent.AddChild(panel);
        int w = (int)size.X, h = (int)size.Y;
        foreach (var x in new[] { 0, w - 40 })
            foreach (var y in new[] { 0, h - 40 })
            {
                var corner = Motif(panel, "corner", x, y, 40, 40);
                corner.FlipH = x != 0;
                corner.FlipV = y != 0;
            }
        foreach (var i in new[] { 1, 5 })
        {
            Rule(panel, 40, i, w - 80);
            Rule(panel, 40, h - i - 1, w - 80);
            Rule(panel, i, 40, 1, height: h - 80);
            Rule(panel, w - i - 1, 40, 1, height: h - 80);
        }
        return panel;
    }

    /// <summary>窗口入场只改变透明度，不移动点击区域。重复开关时清除旧动画。</summary>
    internal static void RevealOnOpen(Control target)
    {
        Tween? reveal = null;
        target.VisibilityChanged += () =>
        {
            reveal?.Kill();
            if (!target.IsVisibleInTree()) return;
            reveal = target.CreateTween();
            reveal.TweenProperty(target, "modulate:a", 1f, .16).From(.35f).SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.Out);
        };
    }

    internal static void Type(Control target, int size, bool display = false)
    {
        target.AddThemeFontOverride("font", display ? Title : Body);
        target.AddThemeFontSizeOverride("font_size", size);
    }

    internal static Label Text(Node parent, string text, int x, int y, int width, int size = 18,
        string color = Ivory, bool display = false, bool centered = false)
    {
        var label = new Label
        {
            Text = text,
            Position = new(x, y),
            Size = new(width, size + 10),
            HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        Type(label, size, display);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }

    internal static Button Action(Node parent, string name, string text, int x, int y, int width, Action pressed,
        string color = Red, int height = 40, int size = 19)
    {
        var button = new Button { Name = name, Text = text, Position = new(x, y), Size = new(width, height) };
        Style(button, color, size);
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }

    /// <summary>小型工具采用描金方印，主命令使用朱砂笔触。键盘焦点不可隐藏。</summary>
    internal static void Style(Button button, string color = Red, int size = 19)
    {
        Type(button, size);
        StyleBox Face(string fill) => button.Size.X < 80 ? Box(fill, "b1986b99") : Brush(fill);
        button.AddThemeStyleboxOverride("normal", Face(color));
        button.AddThemeStyleboxOverride("hover", Face(color == Red ? "c34b30" : "42635c"));
        button.AddThemeStyleboxOverride("pressed", Face("60291f"));
        button.AddThemeStyleboxOverride("disabled", Face("263336"));
        button.AddThemeStyleboxOverride("focus", Box("00000000", Gold));
        button.AddThemeColorOverride("font_color", new Color(Ivory));
        button.AddThemeColorOverride("font_hover_color", new Color("ffde8b"));
        button.AddThemeColorOverride("font_disabled_color", new Color("929e97"));
    }

    internal static Control Veil(Node parent)
    {
        var shade = new ColorRect { Color = new Color("061317a6") };
        parent.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return shade;
    }
}
