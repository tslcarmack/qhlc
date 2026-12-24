using Godot;
using Qhlc.Core.Public;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>单系图谱视图。按配置网格布置节点，前置边与按钮共享同一组中心坐标。</summary>
internal sealed class SkillBranch
{
    private readonly Control _root;
    private readonly Dictionary<int, Button> _buttons = [];
    private readonly List<(int Parent, int Child, Line2D Line)> _edges = [];
    private readonly string _color;
    private readonly IReadOnlyDictionary<int, SkillRecord> _rows;

    internal SkillBranch(Control parent, HeroElement element, IReadOnlyDictionary<int, SkillRecord> rows, Action<int> select)
    {
        _rows = rows;
        _color = Element(element).Color;
        _root = new Control { Position = new(24, 84), Size = new(426, 350), Visible = false };
        parent.AddChild(_root);
        var nodes = SkillTree.Default.Nodes;
        var branch = nodes.Values.Where(n => n.Element == element).ToArray();
        // 地系的真实前置在同一层分出五招，按分支列数收窄间距。
        var columns = Math.Max(6, branch.Max(n => n.Column));
        var pitch = columns == 8 ? 43 : 53;
        var width = pitch * 2 - 6;
        Vector2 Center(SkillNode node) => new(213 + (node.Column - columns / 2) * pitch, 24 + node.Row * 60);
        foreach (var node in branch)
            foreach (var id in node.Requires)
            {
                var a = Center(nodes[id]);
                var b = Center(node);
                var line = new Line2D
                {
                    Width = 2,
                    Points = [a, new(a.X, a.Y + 30), new(b.X, a.Y + 30), b]
                };
                _root.AddChild(line);
                _edges.Add((id, node.Id, line));
            }
        foreach (var node in branch)
        {
            var at = Center(node);
            var button = JadeUi.Action(_root, $"Art{node.Id}", "", (int)at.X - width / 2, (int)at.Y - 21, width,
                () => select(node.Id), Ink, 42, width < 100 ? 14 : 16);
            button.TooltipText = rows[node.Id].Description;
            // 小型回纹标记节点两端，悬停时仍保留当前选中招式的朱色。
            Motif(button, "corner", 0, 0, 13, 13, Gold);
            var end = Motif(button, "corner", width - 13, 29, 13, 13, Gold);
            end.FlipH = end.FlipV = true;
            button.AddThemeStyleboxOverride("pressed", Box(Red, Gold));
            button.AddThemeStyleboxOverride("focus", Box("00000000", Ivory));
            _buttons.Add(node.Id, button);
        }
    }

    /// <summary>未学习时用可研习标记区分前置未达成；已学时显示阶数和配招标记。</summary>
    internal void Refresh(SkillBook book, int selected)
    {
        _root.Visible = _buttons.ContainsKey(selected);
        if (!_root.Visible) return;
        var ranks = book.Ranks;
        foreach (var (id, button) in _buttons)
        {
            var rank = ranks.GetValueOrDefault(id);
            var active = id == selected;
            var ready = book.Check(id) == StudyBlock.None;
            var mark = rank > 0 ? $" {rank}" : ready ? " +" : "";
            button.Text = _rows[id].Name + mark;
            button.AddThemeColorOverride("font_color", new Color(active ? Ivory : rank > 0 ? Gold : ready ? _color : Muted));
            button.AddThemeStyleboxOverride("hover", Box(active ? Red : "38544e", Gold));
            button.AddThemeStyleboxOverride("normal", Box(active ? Red : rank > 0 ? "24443e" : "102022",
                active ? Gold : ready || rank > 0 ? _color : "52605d"));
            if (book.Equipped.Contains(id)) button.Text = "·" + button.Text;
            button.AddThemeFontSizeOverride("font_size", button.Size.X < 100 || button.Text.Length >= 8 ? 13 : 16);
        }
        foreach (var (parent, child, line) in _edges)
            line.DefaultColor = new Color(ranks.ContainsKey(parent)
                ? _color : child == selected ? Gold : "52605d");
    }

    internal void Focus(int id) => _buttons[id].GrabFocus();
}
