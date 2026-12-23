using Godot;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>地图和人物窗口共用的生命、能量条。显示原始数值，条长只用有效上限计算。</summary>
internal sealed class VitalRibbon
{
    private readonly ColorRect _fill;
    private readonly Label _value;
    private readonly int _width;

    internal VitalRibbon(Control parent, int x, int y, int width, bool energy)
    {
        _width = width - 2;
        Rule(parent, x, y, width, "ba995c", 16);
        Rule(parent, x + 1, y + 1, _width, "0b161b", 14);
        _fill = new ColorRect
        {
            Color = new Color(energy ? "24717d" : "ab3727"),
            Position = new(x + 1, y + 1),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(_fill);
        Rule(parent, x + 1, y + 2, _width, "fffad842", 3);
        Text(parent, energy ? "气" : "血", x + 6, y - 4, 22, 14);
        _value = Text(parent, "", x + 24, y - 4, width - 31, 14);
        _value.HorizontalAlignment = HorizontalAlignment.Right;
    }

    internal void Show(int current, int limit)
    {
        _fill.Size = new(_width * Mathf.Clamp((float)current / Math.Max(1, limit), 0, 1), 14);
        _value.Text = $"{current} / {limit}";
    }
}
