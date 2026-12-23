using Godot;
using Qhlc.Core.Nts.Tables;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>以山河卷为标题，选定新旅程后再展开命书。角色确认前不创建会话。</summary>
public partial class LoginController : Control
{
    [Signal]
    public delegate void EnterGameEventHandler();

    public string AssetsRoot { get; set; } = "";
    internal bool HasSave { get; set; }
    internal Func<string, HeroElement, bool, string> StartCampaign { get; set; } = null!;

    private HeroElement _choice = HeroElement.Earth;
    private LineEdit _name = null!;
    private Label _feedback = null!;
    private Control _menu = null!;
    private Control _book = null!;
    private Control _overwrite = null!;
    private Button _new = null!;
    private Button _begin = null!;
    private bool _starting;

    public override void _Ready()
    {
        GetNode<TextureRect>("Background").Texture = Art("mountains");
        var stage = new Control { Size = new(800, 600), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(stage);
        stage.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        _menu = new Control { Size = stage.Size };
        stage.AddChild(_menu);
        // 每个字保持独立基线，模拟题签的收放；不将字形烘进美术底图。
        int[] y = [83, 112, 82, 112];
        for (var i = 0; i < 4; i++)
            Text(_menu, "乾坤旅尘"[i].ToString(), 23 + i * 84, y[i], 124, i % 2 == 0 ? 103 : 88, Ink, true, true);
        Rule(_menu, 363, 94, 25, Red, 48);
        Text(_menu, "三", 363, 97, 25, 16, Ivory, true, true);
        Text(_menu, "国", 363, 115, 25, 16, Ivory, true, true);
        Rule(_menu, 69, 244, 52, "916334");
        Rule(_menu, 295, 244, 52, "916334");
        Text(_menu, "东汉 · 中平元年", 110, 228, 196, 19, "7c3927", centered: true);
        _new = MenuItem("NewJourney", "初入乱世", 297, OpenBook);
        var resume = MenuItem("ContinueJourney", "继续旅程", 357, () => Start(true));
        resume.Disabled = !HasSave;
        MenuItem("EnterButton", "战斗演练", 417, () =>
        {
            if (_starting) return;
            _starting = true;
            EmitSignal(SignalName.EnterGame);
        });
        BuildBook(stage);
        _feedback = Text(stage, "", 22, 505, 385, 16, Ivory, centered: true);
        _feedback.Name = "JourneyFeedback";
        _feedback.Size = new(385, 64);
        _feedback.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _feedback.AddThemeStyleboxOverride("normal", Brush("63261eee"));
        _feedback.Hide();
        (HasSave ? resume : _new).GrabFocus();
        for (var i = 0; i < 9; i++)
        {
            var leaf = Motif(stage, "brush", 0, 0, 8 + i, 3, i % 2 == 0 ? "a43a22" : "b48849");
            var origin = new Vector2(810, 15 + i * 33);
            leaf.Position = origin;
            var fall = leaf.CreateTween().SetLoops();
            fall.TweenInterval(i * .7);
            fall.TweenProperty(leaf, "position", origin + new Vector2(-480, 190), 8 + i % 4).From(origin);
            fall.Parallel().TweenProperty(leaf, "rotation", -5f, 8 + i % 4).From(.3f);
            fall.Parallel().TweenProperty(leaf, "modulate:a", 0f, 2).From(.8f).SetDelay(6 + i % 4);
        }
    }

    private Button MenuItem(string id, string caption, int y, Action pressed)
    {
        var button = JadeUi.Action(_menu, id, caption, 88, y, 240, pressed, height: 53);
        Type(button, 28, true);
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("disabled", new StyleBoxEmpty());
        button.AddThemeColorOverride("font_disabled_color", new Color("7d7e73"));
        button.AddThemeColorOverride("font_hover_color", new Color(Ivory));
        void Select(bool selected)
        {
            button.AddThemeStyleboxOverride("normal", selected ? Brush(Red) : new StyleBoxEmpty());
            button.AddThemeColorOverride("font_color", new Color(selected ? Ivory : Ink));
        }
        Select(false);
        button.FocusEntered += () => Select(true);
        button.FocusExited += () => Select(false);
        button.MouseEntered += () => { if (!button.Disabled) button.GrabFocus(); };
        return button;
    }

    private void BuildBook(Control stage)
    {
        _book = Sheet(stage, "Journey", new(354, 410));
        _book.Position = new(36, 83);
        _book.Hide();
        Text(_book, "命  书", 34, 21, 286, 36, Gold, true, true);
        Rule(_book, 32, 77, 290);
        Text(_book, "姓名", 36, 97, 60, 19, Gold);
        _name = new LineEdit
        {
            Name = "HeroName",
            Text = "子衡",
            MaxLength = 10,
            Position = new(96, 92),
            Size = new(220, 39),
            Alignment = HorizontalAlignment.Center
        };
        Type(_name, 20);
        _name.AddThemeStyleboxOverride("normal", Box("0d171c", "a08052"));
        _name.AddThemeStyleboxOverride("focus", Box("00000000", Gold));
        _name.AddThemeColorOverride("font_color", new Color(Ivory));
        _name.AddThemeColorOverride("caret_color", new Color(Gold));
        _book.AddChild(_name);
        _name.TextChanged += _ => _feedback.Hide();
        Text(_book, "本命四象", 36, 150, 260, 18, Gold);
        var skills = SkillTable.Load(AssetsRoot).ToDictionary(r => r.Id);
        var ability = Text(_book, "", 16, 270, 322, 17, centered: true);
        ability.Name = "StarterSkill";
        var choices = new Dictionary<HeroElement, Button>();
        void Choose(HeroElement element)
        {
            _choice = element;
            foreach (var (key, button) in choices)
            {
                var (title, color) = Element(key);
                var active = key == element;
                button.Text = title;
                button.AddThemeStyleboxOverride("normal", Box(active ? color + "36" : "101c20", active ? color : "5d6358"));
                button.AddThemeColorOverride("icon_normal_color", new Color(active ? color : Muted));
                button.AddThemeColorOverride("font_color", new Color(active ? color : Ivory));
            }
            var id = new HeroGrowth(element).StarterSkill;
            ability.Text = skills.TryGetValue(id, out var skill) ? $"初始特技   {skill.Name}   ·   {skill.Mp} SP" : $"缺少初始特技 {id}";
            ability.AddThemeColorOverride("font_color", new Color(Element(element).Color));
        }
        foreach (var e in Enum.GetValues<HeroElement>())
        {
            var b = JadeUi.Action(_book, "Choose" + e, "", 35 + choices.Count * 73, 185, 64, () => Choose(e), height: 78);
            b.Icon = Art(e.ToString());
            b.IconAlignment = HorizontalAlignment.Center;
            b.VerticalIconAlignment = VerticalAlignment.Top;
            b.AddThemeConstantOverride("icon_max_width", 30);
            b.AddThemeStyleboxOverride("focus", Box("00000000", Gold));
            choices[e] = b;
        }
        Choose(_choice);
        Rule(_book, 32, 311, 290);
        JadeUi.Action(_book, "ReturnMenu", "返回", 30, 335, 104, Back, "38494a");
        _begin = JadeUi.Action(_book, "BeginJourney", "踏入乱世", 137, 333, 185, Confirm, height: 45, size: 21);
        _overwrite = Veil(this);
        _overwrite.Name = "Overwrite";
        var dialog = Sheet(_overwrite, "Confirm", new(396, 208));
        dialog.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        Text(dialog, "重启旅程", 48, 22, 300, 29, Gold, true, true);
        Text(dialog, "新旅程将覆盖当前存档，确定继续？", 28, 76, 340, 18, centered: true);
        JadeUi.Action(dialog, "CancelReplace", "保留旧档", 44, 131, 146, Back, "38494a");
        JadeUi.Action(dialog, "ReplaceJourney", "覆盖存档", 204, 131, 146, () => Start(false));
        _overwrite.Hide();
    }

    private void OpenBook()
    {
        _feedback.Hide();
        _menu.Hide();
        _book.Show();
        _name.GrabFocus();
        _name.SelectAll();
    }

    /// <summary>先检查命书，再询问是否覆盖旧档，避免让无效输入触发危险操作。</summary>
    private void Confirm()
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            ShowError("请填写姓名");
            _name.GrabFocus();
            _name.SelectAll();
            return;
        }
        _feedback.Hide();
        if (!HasSave) { Start(false); return; }
        _book.Hide();
        _overwrite.Show();
        _overwrite.GetNode<Button>("Confirm/CancelReplace").GrabFocus();
    }

    private void Back()
    {
        _feedback.Hide();
        if (_overwrite.Visible)
        {
            _overwrite.Hide();
            _book.Show();
            _begin.GrabFocus();
            return;
        }
        _book.Hide();
        _menu.Show();
        _new.GrabFocus();
    }

    /// <summary>在姓名框消费取消键前处理返回，每次只退出最上层。</summary>
    public override void _Input(InputEvent e)
    {
        if (!_menu.Visible && e.IsActionPressed("ui_cancel"))
        {
            Back();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>仅在游戏接受新会话后锁定入口；失败时还原表单并显示错误。</summary>
    private void Start(bool resume)
    {
        if (_starting) return;
        _starting = true;
        var error = StartCampaign(_name.Text, _choice, resume);
        if (error.Length == 0) return;
        if (_overwrite.Visible) Back();
        ShowError(error);
        _starting = false;
    }

    private void ShowError(string error)
    {
        _feedback.Text = error;
        _feedback.TooltipText = error;
        _feedback.Show();
    }
}
