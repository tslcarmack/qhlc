using Godot;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>地图左上展示命盘，右下为军令。命令与业务由 WorldHudController 桥接。</summary>
internal sealed class CampaignHud
{
    private readonly Label _identity;
    private readonly Label _points;
    private readonly Label _notice;
    private readonly Control _summary;
    private readonly Control _commands;
    // 隐藏军令会释放焦点，关窗时要交还给对应入口。
    private Button? _returnFocus;
    private readonly VitalRibbon _health;
    private readonly VitalRibbon _energy;
    private readonly PlayerCharacter _player;
    private readonly Func<(bool Success, string Text)> _save;
    internal GrowthPanel Growth { get; }
    internal BagPanel Bag { get; }
    internal SkillPanel Skills { get; }
    internal CompanionPanel Officers { get; }
    internal QuestPanel Quests { get; }
    internal TownPanel Town { get; }
    private readonly Label _skillPoints;

    internal CampaignHud(CanvasLayer parent, PlayerCharacter hero, string assetsRoot, Func<(bool, string)> save,
        string notice, Action equip, Action challenge, Action leave, Func<bool> busy,
        PlayerInventory inventory, IEquipCatalog catalog, ItemIcons icons, Action changed,
        Func<int, NpcCharacter> officer, Action<int> duel, QuestInteraction quests)
    {
        _player = hero;
        _save = save;
        var root = new Control { Name = "CampaignHud", MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var element = hero.Growth!.Element;
        _summary = new Control { Name = "Summary", Size = new(294, 94), Position = new(10, 7) };
        root.AddChild(_summary);
        Motif(_summary, "brush", -37, -7, 390, 107, "0b191bf5");
        Motif(_summary, "brush", -50, -4, 390, 100, "0b191bb5").FlipV = true;
        var disk = Box(Ink, Gold);
        disk.SetCornerRadiusAll(39);
        var badge = new Panel { Position = new(0, 7), Size = new(78, 78) };
        badge.AddThemeStyleboxOverride("panel", disk);
        _summary.AddChild(badge);
        Motif(_summary, "dial", 0, 7, 78, 78, Gold);
        Motif(_summary, element.ToString(), 19, 23, 40, 40, Element(element).Color);
        _identity = Text(_summary, "", 84, 7, 208, 17, Gold);
        _identity.Name = "Identity";
        _health = new(_summary, 85, 37, 173, false);
        _energy = new(_summary, 85, 59, 173, true);
        _commands = new Control { Name = "Commands", Size = new(566, 98) };
        root.AddChild(_commands);
        _commands.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight, Control.LayoutPresetMode.KeepSize);
        Motif(_commands, "brush", -40, 0, 694, 120, "0b191bf5");
        _notice = Text(root, notice, 0, 0, 222, 16, Gold, centered: true);
        _notice.AddThemeStyleboxOverride("normal", Brush("091719f0"));
        _notice.Name = "Notice";
        _notice.Size = new(222, 40);
        _notice.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft, Control.LayoutPresetMode.KeepSize);
        _notice.Position += new Vector2(4, -4);
        _notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _notice.MouseFilter = Control.MouseFilterEnum.Ignore;
        Town = new TownPanel(root, quests, assetsRoot, icons, Refresh, () => SetModal(busy()));
        Quests = new QuestPanel(root, quests, assetsRoot, icons, text => _notice.Text = text, () => SetModal(busy()), Town.Open);
        Quests.Changed += Refresh;
        Growth = new GrowthPanel(root, hero, assetsRoot, () => Save(), () => SetModal(busy()));
        Bag = new BagPanel(root, hero, inventory, catalog, icons, Save, changed, () => SetModal(busy()));
        Skills = new SkillPanel(root, hero.Growth, assetsRoot, Save, () => SetModal(busy()));
        Officers = new CompanionPanel(root, hero.Growth, assetsRoot, officer, duel, Save, () => SetModal(busy()));
        Command("OpenGrowth", "人物", "hero", 0, Growth.Toggle);
        Command("OpenEquip", "装备", "armor", 1, equip);
        Command("OpenBag", "行囊", "bag", 2, Bag.Open);
        Command("OpenSkills", "特技", element.ToString(), 3, Skills.Open);
        Command("OpenOfficers", "武将", "dial", 4, Officers.Open);
        Command("Challenge", "讨伐流寇", "battle", 5, challenge);
        Command("SaveJourney", "保存", "scroll", 6, () => Save());
        Command("BackToTitle", "存档退出", "gate", 7, () => { if (Save()) leave(); });
        _skillPoints = Text(_commands, "", 252, 10, 24, 15, Ivory, centered: true);
        _skillPoints.AddThemeStyleboxOverride("normal", Box(Red, Gold));
        _points = Text(_commands, "", 45, 10, 24, 15, Ivory, centered: true);
        _points.AddThemeStyleboxOverride("normal", Box(Red, Gold));
        Refresh();

        void Command(string id, string text, string icon, int index, Action pressed)
        {
            var strong = id == "Challenge";
            var x = 8 + index * 69;
            var size = strong ? 60 : 46;
            var button = JadeUi.Action(_commands, id, "", x, 5, 68,
                () => { if (!busy()) pressed(); }, height: 86);
            button.TooltipText = text;
            foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled" })
                button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
            var top = strong ? 0 : 12;
            var face = Box(strong ? Red : Ink, "bb995d");
            face.SetCornerRadiusAll(size / 2);
            var seal = new Panel
            {
                Position = new((68 - size) / 2, top),
                Size = new(size, size),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            seal.AddThemeStyleboxOverride("panel", face);
            button.AddChild(seal);
            var dim = strong ? 34 : 26;
            Motif(button, icon, (68 - dim) / 2, top + (size - dim) / 2, dim, dim, strong ? Ivory : Gold);
            Text(button, text, 0, 58, 68, 16, strong ? Gold : Ivory, centered: true);
            void Highlight()
            {
                var active = button.IsHovered() || button.HasFocus();
                face.BorderColor = new Color(active ? Ivory : "bb995d");
                face.BgColor = new Color(active ? "804126" : strong ? Red : Ink);
            }
            button.MouseEntered += Highlight;
            button.MouseExited += Highlight;
            button.FocusEntered += Highlight;
            button.FocusExited += Highlight;
            button.ButtonDown += () => face.BgColor = new Color("60291f");
            button.ButtonUp += Highlight;
        }
    }

    /// <summary>窗口打开时只保留背景和窗口，避免重复数值与输入穿透。</summary>
    internal void SetModal(bool busy)
    {
        if (busy)
            _returnFocus = Town.Visible || Quests.Visible ? Quests.ReturnFocus :
                _commands.GetNode<Button>(Growth.Visible ? "OpenGrowth" : Bag.Visible ? "OpenBag" :
                Skills.Visible ? "OpenSkills" : Officers.Visible ? "OpenOfficers" : "OpenEquip");
        _summary.Visible = _commands.Visible = _notice.Visible = !busy;
        Quests.SetMapVisible(!busy);
        foreach (var button in _commands.GetChildren().OfType<Button>())
            button.Disabled = busy;
        if (!busy && _returnFocus != null)
        {
            _returnFocus.GrabFocus();
            _returnFocus = null;
        }
    }

    internal bool Save()
    {
        Refresh();
        var result = _save();
        _notice.Text = result.Text;
        return result.Success;
    }

    private void Refresh()
    {
        var g = _player.Growth!;
        var s = _player.EffectiveStats();
        _identity.Text = _player.Name.Length > 6 ? $"{_player.Name} 等级 {g.Level}" :
            $"{_player.Name} · {Element(g.Element).Title}系  等级 {g.Level}";
        _identity.AddThemeFontSizeOverride("font_size", _player.Name.Length > 6 ? 14 : 17);
        _identity.TooltipText = _identity.Text;
        _health.Show(s.Hp, s.MaxHp);
        _energy.Show(s.Sp, s.MaxSp);
        _points.Text = g.FreePoints.ToString();
        _points.Visible = g.FreePoints > 0;
        _skillPoints.Text = g.SkillPoints.ToString();
        _skillPoints.Visible = g.SkillPoints > 0;
    }
}
