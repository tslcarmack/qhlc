using Godot;

namespace Qhlc.Game;

/// <summary>地图事件随镜头和场景一起移动。人物仍用地图动画，热区包含名字和立像。</summary>
internal static class QuestMarkers
{
    /// <summary>挂到地图排序层；仅剧情模式调用，返回需逐帧推进的说话人。</summary>
    internal static ActorView Mount(Node2D parent, string assets, QuestInteraction source, QuestPanel panel)
    {
        var actor = new Node2D { Name = "StoryActor" };
        parent.AddChild(actor);
        var sprite = new Sprite2D();
        actor.AddChild(sprite);
        var view = new ActorView(actor, sprite);
        view.BindAssetsRoot(assets);
        view.Prime(source.Speaker);
        var talk = Hotspot(actor, "TalkNpc", source.Region.SpeakerName, 132);
        panel.MapVisibility += visible => talk.Visible = visible;
        talk.Pressed += () => panel.Talk(talk);
        if (source.Region.Chest is { } point)
        {
            var chest = new Node2D { Name = "StoryChest", Position = new(point.X, point.Y) };
            parent.AddChild(chest);
            var icon = new Sprite2D { Texture = panel.ChestIcon, Position = new(0, -16) };
            chest.AddChild(icon);
            var open = Hotspot(chest, "InspectChest", "旧木箱", 68);
            panel.MapVisibility += visible => open.Visible = visible;
            open.Pressed += () => panel.Inspect(open);
            void Refresh()
            {
                var taken = source.Journal.Progress.ChestOpened;
                open.GetNode<Label>("Caption").Text = taken ? "已开启" : "旧木箱";
                icon.Modulate = taken ? new Color("aaa69c") : Colors.White;
            }
            panel.Changed += Refresh;
            Refresh();
        }
        return view;
    }

    private static Button Hotspot(Node2D parent, string name, string caption, int height)
    {
        var button = new Button
        {
            Name = name,
            Position = new(-43, -height),
            Size = new(86, height + 5),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        parent.AddChild(button);
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" })
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        var label = JadeUi.Text(button, caption, 0, 0, 86, 17, JadeUi.Gold, centered: true);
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
