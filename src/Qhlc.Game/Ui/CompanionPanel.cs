using Godot;
using Qhlc.Core.Nts.Tables;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>武将名册。邀约即时入册，编队仅编辑有序草稿，单挑由地图切换到独立战斗。</summary>
internal sealed class CompanionPanel
{
    private readonly HeroGrowth _hero;
    private CompanionRoster Roster => _hero.Companions;
    private readonly Func<int, NpcCharacter> _officer;
    private readonly Action<int> _duel;
    private readonly Func<bool> _save;
    private readonly string _assets;
    private readonly Dictionary<int, string> _skills;
    private readonly Control _veil;
    private readonly HeroFigure _portrait;
    private readonly Label _name, _stats, _story, _techniques, _condition, _bond, _count;
    private readonly Button _action, _commit, _left, _right;
    private readonly Dictionary<int, Button> _entries = [];
    private readonly List<Button> _slots = [];
    private List<int> _order = [];
    private int _id;
    internal bool Visible => _veil.Visible;

    internal CompanionPanel(Control parent, HeroGrowth hero, string assets, Func<int, NpcCharacter> officer,
        Action<int> duel, Func<bool> save, Action visibilityChanged)
    {
        _hero = hero;
        _assets = assets;
        _officer = officer;
        _duel = duel;
        _save = save;
        _skills = NtsTemplates.For(assets).Skills.ToDictionary(r => r.Id, r => r.Name);
        _veil = Veil(parent);
        var sheet = Sheet(_veil, "CompanionPanel", new(714, 510));
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        Text(sheet, "武将录", 35, 21, 145, 33, Gold, true);
        _count = Text(sheet, "", 178, 30, 226, 17, Muted);
        JadeUi.Action(sheet, "CloseOfficers", "×", 643, 26, 36, Close, Ink, 34).TooltipText = "关闭并放弃编队更改";
        Rule(sheet, 33, 74, 648);
        Rule(sheet, 249, 93, 1, height: 254);
        var list = new ScrollContainer
        {
            Position = new(30, 91),
            Size = new(210, 260),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true
        };
        sheet.AddChild(list);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 6);
        list.AddChild(rows);
        foreach (var profile in CompanionProfile.All.Values)
        {
            int id = profile.Id;
            var button = JadeUi.Action(rows, $"Officer{id}", "", 0, 0, 194, () => Select(id), Ink, 46, 18);
            button.CustomMinimumSize = new(194, 46);
            Motif(button, profile.Element.ToString(), 15, 10, 26, 26, Element(profile.Element).Color);
            _entries.Add(id, button);
        }
        _portrait = new(sheet, 267, 86, 126);
        _name = Text(sheet, "", 416, 94, 250, 29, Gold, true);
        _stats = Text(sheet, "", 417, 138, 257, 16);
        _stats.Size = new(257, 48);
        _techniques = Text(sheet, "", 417, 186, 262, 16, Gold);
        _story = Text(sheet, "", 276, 215, 394, 17, Muted);
        _story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.Size = new(394, 55);
        _condition = Text(sheet, "", 265, 269, 415, 16, Gold, centered: true);
        _condition.Name = "OfficerNotice";
        _action = JadeUi.Action(sheet, "OfficerAction", "", 365, 303, 216, Act);
        Rule(sheet, 33, 360, 648);
        Text(sheet, "阵序", 36, 379, 60, 20, Gold, true);
        for (int i = 0; i < CompanionRoster.Capacity; i++)
        {
            int index = i;
            _slots.Add(JadeUi.Action(sheet, $"OfficerSlot{i}", "", 102 + i * 117, 375, 115,
                () => Select(_order[index]), Jade, 40, 17));
        }
        _left = JadeUi.Action(sheet, "OfficerEarlier", "←", 581, 375, 43, () => Shift(-1), Ink);
        _right = JadeUi.Action(sheet, "OfficerLater", "→", 633, 375, 43, () => Shift(1), Ink);
        _left.TooltipText = "向前调一位";
        _right.TooltipText = "向后调一位";
        _bond = Text(sheet, "", 36, 443, 387, 16, Muted);
        _bond.Name = "Bond";
        _commit = JadeUi.Action(sheet, "CommitOfficers", "确认布阵", 432, 435, 138, Commit);
        JadeUi.Action(sheet, "DiscardOfficers", "返回", 573, 435, 106, Close, Ink);
        _veil.Hide();
        _veil.VisibilityChanged += visibilityChanged;
    }

    /// <summary>打开时重新读取战后名册，优先定位最近结识的武将。</summary>
    internal void Open()
    {
        _order = [.. Roster.Deployed];
        _veil.Show();
        Select(Roster.Known.Count > 0 ? Roster.Known[^1] : _entries.Keys.First());
    }

    internal void Close() => _veil.Hide();

    private void Shift(int offset)
    {
        int from = _order.IndexOf(_id);
        int to = from + offset;
        if (from < 0 || to < 0 || to >= _order.Count) return;
        (_order[from], _order[to]) = (_order[to], _order[from]);
        Select(_id);
    }

    private void Commit()
    {
        var previous = Roster.Deployed;
        if (!Roster.TryDeploy(_order)) return;
        if (_save()) Close();
        else
        {
            Roster.TryDeploy(previous);
            _condition.Text = "存档失败，布阵未生效";
        }
    }

    /// <summary>已结识者切换出战或候补；未结识者按配置发起邀约或独立单挑。</summary>
    private void Act()
    {
        var p = CompanionProfile.All[_id];
        if (Roster.Known.Contains(_id))
        {
            if (!_order.Remove(_id)) _order.Add(_id);
            Select(_id);
            return;
        }
        if (!_order.SequenceEqual(Roster.Deployed) || !Roster.Eligible(_id, p.Route)) return;
        if (p.Route == RecruitRoute.Duel)
        {
            Close();
            _duel(_id);
            return;
        }
        if (!Roster.Recruit(_id, p.Route)) return;
        Select(_id);
        _condition.Text = _save() ? $"{p.Name} 已入册 · {Element(p.Element).Title}系已开放" : "已入册，存档失败，请回地图重试保存";
    }

    private void Select(int id)
    {
        _id = id;
        var p = CompanionProfile.All[id];
        var known = Roster.Known.Contains(id);
        int index = _order.IndexOf(id);
        bool pending = !_order.SequenceEqual(Roster.Deployed);
        foreach (var (key, entry) in _entries)
        {
            var state = _order.Contains(key) ? "出战" : Roster.Known.Contains(key) ? "候补" : "待访";
            entry.Text = $"    {CompanionProfile.All[key].Name}   {state}";
            entry.AddThemeStyleboxOverride("normal", Brush(key == id ? Red : "173433"));
            entry.AddThemeStyleboxOverride("hover", Brush(key == id ? Red : Jade));
        }
        _entries[id].GrabFocus();
        _count.Text = $"已结识 {Roster.Known.Count} / {_entries.Count}   出战 {_order.Count} / {CompanionRoster.Capacity}";
        _portrait.Refresh(_assets, _officer(id));
        _name.Text = $"{p.Name} · {Element(p.Element).Title}系";
        _stats.Text = $"生命 {p.Hp}   气力 {p.Sp}\n攻 {p.Attack}  防 {p.Defense}  知 {p.Intellect}  敏 {p.Agility}";
        _techniques.Text = string.Join("  ·  ", p.Skills.Select(s => _skills[s]));
        int pause = p.Story.IndexOf('。');
        _story.Text = pause >= 0 && pause < p.Story.Length - 1 ? p.Story.Insert(pause + 1, "\n") : p.Story;
        var conflict = _order.FirstOrDefault(other => other != id && CompanionProfile.All[other].Element == p.Element);
        _action.Disabled = known ? conflict != 0 || index < 0 && _order.Count >= CompanionRoster.Capacity
            : pending || !Roster.Eligible(id, p.Route);
        _action.Text = known ? index >= 0 ? "转入候补" : "加入出战" : p.Route == RecruitRoute.Invite ? "邀请入册" : "发起单挑";
        _condition.Text = known ? conflict != 0 ? $"同系武将 {CompanionProfile.All[conflict].Name} 已出战" : $"已结识 · {Element(p.Element).Title}系可研习"
            : pending ? "请先确认布阵或返回" : _hero.Level < p.Level ? $"主角达到 {p.Level} 级后可拜访"
            : p.Route == RecruitRoute.Invite ? "剿寇扬名 · 可邀同行" : "单挑 · 对手生命不高于一半时可招降";
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].Disabled = i >= _order.Count;
            _slots[i].Text = i < _order.Count ? $"{i + 1}  {CompanionProfile.All[_order[i]].Name}" : "空位";
        }
        _left.Disabled = index <= 0;
        _right.Disabled = index < 0 || index == _order.Count - 1;
        var bonded = _order.Select(key => CompanionProfile.All[key]).FirstOrDefault(v => v.Element == _hero.Element);
        _bond.Text = bonded == null ? $"本命 · {Element(_hero.Element).Title}系   同系武将未出战" :
            $"同袍 · 主角与{bonded.Name} 攻击、知力各 +{CompanionRoster.BondBonus}";
        _commit.Disabled = !pending;
    }
}
