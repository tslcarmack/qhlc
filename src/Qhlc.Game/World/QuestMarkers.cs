using Godot;
using Qhlc.Player.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>排序层中的人物、宝箱和驿道路标。点击只请求寻路，抵达后由地图分发交互。</summary>
internal sealed class QuestMarkers
{
    private readonly List<(ActorView View, NpcCharacter Actor)> _actors = [];

    private readonly List<(Node2D Post, Button Sign)> _signs = [];

    internal QuestMarkers(Node2D parent, string assets, QuestInteraction source, QuestPanel panel,
        Action<MapPoint, Action?> approach)
    {
        foreach (var resident in source.Region.Residents)
        {
            var actor = new Node2D { Name = $"{resident.Role}Actor" };
            parent.AddChild(actor);
            var sprite = new Sprite2D();
            actor.AddChild(sprite);
            var view = new ActorView(actor, sprite);
            var character = source.Actor(resident);
            view.BindAssetsRoot(assets);
            view.Prime(character);
            _actors.Add((view, character));
            var name = resident.Role == ResidentRole.Story ? "TalkNpc" : $"Talk{resident.Role}";
            var talk = Hotspot(actor, name, resident.Name, 114);
            void RefreshActor() => actor.Visible = source.Present(resident);
            panel.Changed += RefreshActor;
            RefreshActor();
            panel.MapVisibility += visible => talk.Visible = visible;
            talk.Pressed += () => approach(resident.Point, () => panel.Talk(talk, resident));
        }

        foreach (var gate in source.Gates)
        {
            var sign = gate.Sign;
            var post = new Node2D { Name = $"Road{gate.Trigger.Id}", Position = new(sign.X, sign.Y) };
            parent.AddChild(post);
            var caption = gate.Label;
            var width = Math.Max(86, caption.Length * 18 + 8);
            var road = Hotspot(post, $"RoadSign{gate.Destination}", caption, 86, width);
            road.Position = new(Math.Max(-sign.X, -width / 2), -86);
            _signs.Add((post, road));
            JadeUi.Motif(road, "gate", width / 2 - 23, 32, 50, 50, JadeUi.Ink);
            JadeUi.Motif(road, "gate", width / 2 - 25, 30, 50, 50, JadeUi.Gold);
            panel.MapVisibility += visible => road.Visible = visible;
            road.Pressed += () => approach(sign, null);
        }

        if (source.Region.Chest is { } point)
        {
            var chest = new Node2D { Name = "StoryChest", Position = new(point.X, point.Y) };
            parent.AddChild(chest);
            var icon = new Sprite2D { Texture = panel.ChestIcon, Position = new(0, -16) };
            chest.AddChild(icon);
            var open = Hotspot(chest, "InspectChest", "旧木箱", 68);
            panel.MapVisibility += visible => open.Visible = visible;
            open.Pressed += () => approach(point, () => panel.Inspect(open));
            void Refresh()
            {
                var taken = source.Journal.Progress.ChestOpened;
                open.GetNode<Label>("Caption").Text = taken ? "已开启" : "旧木箱";
                icon.Modulate = taken ? new Color("aaa69c") : Colors.White;
            }
            panel.Changed += Refresh;
            Refresh();
        }
    }

    /// <summary>与地图角色同步播放站立动作。</summary>
    internal void Tick(double delta)
    {
        foreach (var (view, actor) in _actors) view.Tick(delta, actor);
        // 路牌接近命盘、行记或方位栏时向下展开，路口本身始终留在世界坐标。
        foreach (var (post, sign) in _signs)
        {
            var anchor = post.GetGlobalTransformWithCanvas().Origin;
            var left = anchor.X + sign.Position.X;
            var right = left + sign.Size.X;
            var top = left < 266 ? 165 : left < 350 || right > post.GetViewportRect().Size.X - 184 ? 110 : 0;
            sign.Position = new(sign.Position.X, anchor.Y < top + 86 ? 0 : -86);
        }
    }

    private static Button Hotspot(Node2D parent, string name, string caption, int height, int width = 86)
    {
        var button = new Button
        {
            Name = name,
            FocusMode = Control.FocusModeEnum.Click,
            Position = new(-width / 2, -height),
            Size = new(width, height + 5),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        parent.AddChild(button);
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" })
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        var label = JadeUi.Text(button, caption, 0, 0, width, 17, JadeUi.Gold, centered: true);
        label.Name = "Caption";
        void Highlight() => label.AddThemeStyleboxOverride("normal",
            JadeUi.Brush(button.IsHovered() || button.HasFocus() ? JadeUi.Red : "091719f5"));
        button.FocusEntered += Highlight;
        button.FocusExited += Highlight;
        button.MouseEntered += Highlight;
        button.MouseExited += Highlight;
        Highlight();
        return button;
    }
}
