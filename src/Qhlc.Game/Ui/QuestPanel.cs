using Godot;
using Qhlc.Dialogue.Public;
using Qhlc.Quest.Public;
using Qhlc.World.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>共用一张漆面显示人物对话、行记和宝箱。选路先看目标与酬谢，再确认落盘。</summary>
internal sealed partial class QuestPanel
{
    private readonly QuestInteraction _source;
    private readonly Action<string> _notice;
    private readonly Control _map, _veil;
    private readonly Label _trackedTitle, _objective, _title, _subtitle, _body, _hint;
    private readonly Button _log, _close, _first, _second;
    private readonly Control _portrait;
    private readonly HeroFigure _figure;
    private readonly string _assets;
    private readonly Action<Resident> _service;
    private readonly List<(RoadGate Gate, Label Label, string Name)> _directions = [];
    private readonly Dictionary<int, (int East, int South)> _bearings = new();
    private readonly TextureRect _emblem;
    private readonly ItemIcons _icons;
    private Action? _primary, _secondary;
    internal event Action? Changed;
    internal event Action<bool>? MapVisibility;
    internal Button ReturnFocus { get; private set; }
    internal bool Visible => _veil.Visible;
    // Item.Dat 的陈旧木箱，按表中图号定位归档条目。
    internal Texture2D? ChestIcon => _icons.Get(29171);
    private QuestJournal Journal => _source.Journal;

    internal QuestPanel(Control root, QuestInteraction source, string assets, ItemIcons icons,
        Action<string> notice, Action visibilityChanged, Action<Resident> service)
    {
        _source = source;
        _assets = assets;
        _service = service;
        _notice = notice;
        _icons = icons;
        _map = new Control { Name = "QuestMap", MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(_map);
        _map.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _log = JadeUi.Action(_map, "OpenJournal", "", 8, 103, 256, Log, "091719ec", 62);
        ReturnFocus = _log;
        Motif(_log, "scroll", 22, 16, 29, 29, Gold);
        _trackedTitle = Text(_log, source.Title, 60, 3, 176, 19, Gold, true);
        _objective = Text(_log, source.Objective, 60, 29, 180, 15);
        _objective.Name = "QuestObjective";
        var area = source.Region;
        var road = new Control { Size = new(172, 95), MouseFilter = Control.MouseFilterEnum.Ignore };
        _map.AddChild(road);
        road.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize);
        Motif(road, "brush", -8, 4, 204, 52, "091719ed");
        Text(road, area.Name, 0, 9, 172, 29, Gold, true, true).Name = "AreaName";
        foreach (var gate in source.Gates)
        {
            var label = Text(road, "", -12, 54 + _directions.Count * 28, 182, 16, Gold, centered: true);
            label.AddThemeStyleboxOverride("normal", Brush("091719e0"));
            _directions.Add((gate, label, gate.Label));
        }
        UpdateDirection(source.Foot);

        _veil = Veil(root);
        _veil.Name = "QuestVeil";
        var sheet = Sheet(_veil, "QuestPanel", new(724, 246));
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom, Control.LayoutPresetMode.KeepSize);
        sheet.Position -= new Vector2(0, 30);
        _portrait = new Control { Position = new(32, 37), MouseFilter = Control.MouseFilterEnum.Ignore };
        sheet.AddChild(_portrait);
        _figure = new HeroFigure(_portrait, 0, 0, 116);
        _emblem = Motif(sheet, "scroll", 56, 58, 68, 68, Gold);
        _emblem.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        _subtitle = Text(sheet, "", 22, 158, 136, 17, Gold, centered: true);
        _title = Text(sheet, "", 168, 18, 510, 31, Gold, true);
        Rule(sheet, 168, 64, 515);
        _body = Text(sheet, "", 168, 72, 516, 19);
        _body.Name = "QuestLine";
        _body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _body.VerticalAlignment = VerticalAlignment.Top;
        _body.Size = new(516, 77);
        _hint = Text(sheet, "", 168, 149, 518, 16, Gold);
        _hint.Name = "QuestHint";
        _first = JadeUi.Action(sheet, "QuestFirst", "", 157, 183, 166, () => _primary?.Invoke());
        _second = JadeUi.Action(sheet, "QuestSecond", "", 325, 183, 166, () => _secondary?.Invoke(), Jade);
        _close = JadeUi.Action(sheet, "CloseQuest", "返回", 546, 183, 140, Close, Ink);
        _veil.Hide();
        _veil.VisibilityChanged += visibilityChanged;
    }

    /// <summary>其他窗口打开时一起撤下追踪、出口和地图交互焦点。</summary>
    internal void SetMapVisible(bool visible)
    {
        _map.Visible = visible;
        MapVisibility?.Invoke(visible);
    }

    internal void Close()
    {
        if (_source.Chapter.Stage == ChapterStage.Opening)
        {
            try { _source.FinishOpening(); }
            catch (Exception ex)
            {
                GD.PrintErr($"Opening: {ex}");
                _hint.Text = "保存失败，请重试";
                return;
            }
        }
        _close.Text = "返回";
        _veil.Hide();
    }

    /// <summary>只显示相对于玩家的道路方向，不接收输入。旧档在远处也可辨认归途。</summary>
    internal void UpdateDirection(MapPoint foot)
    {
        foreach (var (gate, label, name) in _directions)
        {
            var x = gate.Sign.X - foot.X;
            var y = gate.Sign.Y - foot.Y;
            var east = Math.Abs(x) * 2 < Math.Abs(y) ? 0 : Math.Sign(x);
            var south = Math.Abs(y) * 2 < Math.Abs(x) ? 0 : Math.Sign(y);
            if (_bearings.TryGetValue(gate.Trigger.Id, out var last) && last == (east, south)) continue;
            _bearings[gate.Trigger.Id] = (east, south);
            var vertical = south == 0 ? "" : south < 0 ? "北" : "南";
            var horizontal = east == 0 ? "" : east < 0 ? "西" : "东";
            label.Text = $"{name} · {horizontal}{vertical}道";
        }
    }

    internal void TravelFailed() => _notice("未能启程，请检查地图和存档");

    private void Log()
    {
        if (_source.TrackingChapter)
        {
            Show(_log, _source.Title, _source.Chapter.Completed ? "行记 · 已完成" : "行记 · 寻人",
                _source.Chapter.Completed ? _source.Chapter.Story.Lines["after"] : "过关四十七人，归四十六人。荀采正在涿郡广场清点名册。\n" + Journal.Route!.Ending,
                _source.Objective);
            return;
        }
        var q = Journal.Quest;
        var route = Journal.Route;
        var done = Journal.Progress.Stage == QuestStage.Completed;
        var title = Journal.Progress.Stage switch
        {
            QuestStage.Available => "待接取",
            QuestStage.Active => "进行中",
            QuestStage.Ready => "待复命",
            _ => "已完成"
        };
        Show(_log, q.Title, "行记 · " + title, done ? route!.Ending : route?.Dispatch ?? q.Offer,
            Journal.Objective + (route == null ? "" : "    酬谢：" + route.Reward.Label));
    }

    /// <summary>每次交谈都重新读取条件，提交前可随时返回。</summary>
    internal void Talk(Button origin, Resident resident)
    {
        if (!_source.CanTalk(resident)) return;
        _figure.Refresh(_assets, _source.Actor(resident));
        if (_source.ReadChapter(resident) is { } scene)
        {
            ReadPage(origin, resident, scene, 0);
            return;
        }
        if (resident.Role != ResidentRole.Story)
        {
            Show(origin, resident.Name, _source.Region.Name, resident.Greeting, "", portrait: true);
            Option(0, resident.Offer, () =>
            {
                _service(resident);
                Close();
            });
            return;
        }
        var dialogue = QuestDialogue.Read(Journal, _source.Region.District);
        Show(origin, resident.Name, _source.Region.Name, dialogue.Line, Journal.Objective, portrait: true);
        for (var i = 0; i < dialogue.Choices.Count; i++)
        {
            var choice = dialogue.Choices[i];
            var command = choice.Command;
            var reward = Journal.Preview(_source.Region.District, command)?.Reward;
            if (reward != null) _hint.Text = "酬谢：" + reward.Label;
            Option(i, choice.Label, () =>
            {
                if (command.Action == QuestAction.Accept)
                {
                    var route = Journal.Quest.Routes.Single(r => r.Id == command.RouteId);
                    Show(origin, resident.Name, route.Choice, route.Dispatch,
                        route.Task + "    酬谢：" + route.Reward.Label, portrait: true);
                    Option(0, "接下委托", () => Submit(command));
                }
                else Submit(command);
            });
        }
    }

    /// <summary>空箱仍可查看，但不提供再次领取的入口。</summary>
    internal void Inspect(Button origin)
    {
        if (_source.Region.Chest?.InReach(_source.Foot) != true) return;
        var reward = Journal.Quest.ChestReward;
        var empty = Journal.Progress.ChestOpened;
        Show(origin, "陈旧的木箱", _source.Region.Name, empty ? "箱底只剩几片干草。" : "木盖上刻着一个小小的「医」字。里面的药包仍然干燥。",
            empty ? "已开启" : reward.Label, icon: ChestIcon);
        if (!empty) Option(0, "收入行囊", () => Submit(new(QuestAction.OpenChest)));
    }

    private void Show(Button origin, string title, string sub, string body, string hint, bool portrait = false,
        Texture2D? icon = null)
    {
        ReturnFocus = origin;
        _title.Text = title;
        _subtitle.Text = sub;
        _body.Text = body;
        _hint.Text = hint;
        _portrait.Visible = portrait;
        _emblem.Visible = !portrait;
        _emblem.Texture = icon ?? Art("scroll");
        _emblem.Modulate = icon == null ? new Color(Gold) : Colors.White;
        _first.Visible = _second.Visible = false;
        _primary = _secondary = null;
        _veil.Show();
        _close.GrabFocus();
    }

    private void Option(int index, string label, Action pressed)
    {
        var button = index == 0 ? _first : _second;
        if (index == 0) _primary = pressed;
        else _secondary = pressed;
        button.Text = label;
        button.Show();
    }

    private void Submit(QuestCommand command)
    {
        var reward = Journal.Preview(_source.Region.District, command)?.Reward;
        try { _source.Submit(command); }
        catch (Exception ex)
        {
            GD.PrintErr($"Quest: {ex}");
            _hint.Text = ex is InvalidOperationException ? ex.Message : "保存失败，进度未变，请重试";
            return;
        }
        RefreshTracker();
        _notice(reward == null ? Journal.Objective : "获得 " + reward.Label);
        if (command.Action == QuestAction.Report)
            Talk(ReturnFocus, _source.Region.Residents.Single(n => n.Role == ResidentRole.Story));
        else Close();
    }
}
