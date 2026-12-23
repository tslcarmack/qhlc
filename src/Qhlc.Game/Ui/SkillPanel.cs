using Godot;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>地图特技谱。研习、换招、重置共用一份临时草稿，确认后才写入主角。</summary>
internal sealed class SkillPanel
{
    private static SkillTree Tree => SkillTree.Default;
    private readonly HeroGrowth _hero;
    private readonly Func<bool> _save;
    private readonly Control _veil;
    private readonly Panel _sheet;
    private readonly Panel _confirm;
    private readonly Dictionary<int, SkillRecord> _rows;
    private readonly Dictionary<HeroElement, SkillBranch> _branches = [];
    private readonly Dictionary<HeroElement, Button> _tabs = [];
    private readonly List<Button> _slots = [];
    private readonly Label _points, _title, _info, _detail, _condition, _notice, _refund;
    private readonly Button _study, _equip, _reset, _commit, _keep;
    private readonly TextureRect _seal;
    private SkillBook _draft = null!;
    private int _id;
    internal bool Visible => _veil.Visible;

    internal SkillPanel(Control parent, HeroGrowth hero, string assetsRoot, Func<bool> save, Action visibilityChanged)
    {
        _hero = hero;
        _save = save;
        _rows = SkillTable.Load(assetsRoot).ToDictionary(r => r.Id);
        _veil = Veil(parent);
        _sheet = Sheet(_veil, "SkillPanel", new(744, 548));
        _sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        Text(_sheet, "特技谱", 31, 22, 112, 32, Gold, true);
        foreach (var element in Enum.GetValues<HeroElement>())
        {
            var tab = JadeUi.Action(_sheet, $"Branch{element}", "    " + Element(element).Title, 149 + ((int)element - 1) * 78,
                25, 70, () => Select(Tree.Nodes.Values.Single(n => n.Element == element && n.Row == 0).Id), Ink);
            Motif(tab, element.ToString(), 7, 7, 26, 26, Element(element).Color);
            _tabs.Add(element, tab);
            _branches.Add(element, new SkillBranch(_sheet, element, _rows, Select));
        }
        _points = Text(_sheet, "", 493, 24, 162, 20, Gold, centered: true);
        _points.Name = "SkillPoints";
        JadeUi.Action(_sheet, "CloseSkills", "×", 674, 27, 36, Cancel, Ink, 34).TooltipText = "取消更改";
        Rule(_sheet, 31, 76, 682);
        Rule(_sheet, 464, 92, 1, height: 335);
        Motif(_sheet, "dial", 485, 94, 62, 62, Gold);
        _seal = Motif(_sheet, "Earth", 498, 107, 36, 36);
        _title = Text(_sheet, "", 556, 92, 160, 26, Gold, true);
        _title.Name = "ArtTitle";
        _info = Text(_sheet, "", 556, 129, 160, 16);
        _info.Name = "ArtInfo";
        _detail = Text(_sheet, "", 488, 166, 218, 17);
        _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detail.Size = new(222, 58);
        Rule(_sheet, 488, 234, 219);
        _condition = Text(_sheet, "", 488, 245, 224, 16, Muted);
        _condition.Name = "ArtCondition";
        _condition.Size = new(224, 68);
        _notice = Text(_sheet, "", 478, 313, 238, 16, Gold, centered: true);
        _notice.Name = "StudyNotice";
        _study = JadeUi.Action(_sheet, "StudyArt", "", 490, 345, 211, Study);
        _equip = JadeUi.Action(_sheet, "ToggleArt", "", 490, 390, 211, Toggle, Jade);
        Rule(_sheet, 31, 441, 682);
        Text(_sheet, "出战", 31, 452, 52, 18, Gold);
        for (int i = 0; i < Tree.Slots; i++)
        {
            int index = i;
            _slots.Add(JadeUi.Action(_sheet, $"ArtSlot{i}", "", 87 + i * 97, 451, 94,
                () => Select(_draft.Equipped[index]), Ink, 33, 16));
        }
        _reset = JadeUi.Action(_sheet, "ResetArts", "重置", 604, 451, 105, AskReset, Ink, 33, 17);
        _commit = JadeUi.Action(_sheet, "CommitArts", "确认配招", 470, 492, 130, Commit);
        JadeUi.Action(_sheet, "DiscardArts", "取消", 604, 492, 108, Cancel, Ink);
        Text(_sheet, "本命 · " + Element(hero.Element).Title + "系", 32, 493, 165, 17, Muted);

        _confirm = Sheet(_veil, "ResetArtDialog", new(406, 199));
        _confirm.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        Text(_confirm, "重置四系特技？", 26, 24, 354, 27, Gold, true, true);
        _refund = Text(_confirm, "", 22, 76, 362, 17, centered: true);
        _keep = JadeUi.Action(_confirm, "KeepArts", "取消", 57, 127, 140, ReturnToBook, Jade);
        JadeUi.Action(_confirm, "ClearArts", "重置草稿", 206, 127, 140, () =>
        {
            _draft.Reset();
            ReturnToBook();
            Select(_hero.StarterSkill);
        });
        _confirm.Hide();
        _veil.Hide();
        _veil.VisibilityChanged += visibilityChanged;
    }

    /// <summary>每次从正式进度重建草稿，不沿用上次取消的选择。</summary>
    internal void Open()
    {
        _draft = _hero.PlanSkills();
        _veil.Show();
        Select(_hero.StarterSkill);
    }

    /// <summary>取消先回退确认层，再关闭窗口并归还地图焦点。</summary>
    internal void Cancel()
    {
        if (_confirm.Visible) ReturnToBook();
        else _veil.Hide();
    }

    private void AskReset()
    {
        _refund.Text = $"仅保留本命一阶，返还 {_draft.Spent} 点技能点。";
        _sheet.Hide();
        _confirm.Show();
        _keep.GrabFocus();
    }

    private void ReturnToBook()
    {
        _confirm.Hide();
        _sheet.Show();
        _reset.GrabFocus();
    }

    private void Study()
    {
        if (_draft.Study(_id)) Select(_id);
    }

    private void Toggle()
    {
        if (_draft.Toggle(_id)) Select(_id);
    }

    private void Commit()
    {
        var before = _hero.PlanSkills();
        _hero.CommitSkills(_draft);
        if (_save()) _veil.Hide();
        else
        {
            _hero.CommitSkills(before);
            _notice.Text = "存档失败，草稿已保留";
        }
    }

    /// <summary>从同一份草稿刷新分支、可执行动作和实际气力，切系不清空草稿。</summary>
    private void Select(int id)
    {
        _id = id;
        var node = Tree.Nodes[id];
        var element = node.Element;
        var row = _rows[id];
        var ranks = _draft.Ranks;
        var rank = ranks.GetValueOrDefault(id);
        var slots = _draft.Equipped;
        var equipped = slots.Contains(id);
        foreach (var (e, branch) in _branches)
        {
            branch.Refresh(_draft, id);
            _tabs[e].AddThemeStyleboxOverride("normal", Box(e == element ? Jade : Ink, e == element ? Gold : "73664e"));
        }
        _branches[element].Focus(id);
        _points.Text = $"技能点  {_draft.Remaining}";
        _seal.Texture = Art(element.ToString());
        _seal.Modulate = new Color(Element(element).Color);
        _title.Text = row.Name;
        // 原表说明较短；较长的招式分成均衡两行，避免单字悬在行尾。
        _detail.Text = row.Description.Length > 12
            ? row.Description.Insert((row.Description.Length + 1) / 2, "\n") : row.Description;
        int cost = Tree.SpCost(row.Mp, rank);
        _info.Text = $"{rank} / {Tree.MaxRank} 阶   气力 {cost}";
        var requirement = node.Requires.Count == 0 ? "入门" :
            string.Join("、", node.Requires.Select(p => _rows[p].Name)) + " " + node.RequiredRank + "阶";
        var next = rank switch
        {
            0 => "初研 · 一阶",
            _ when rank == Tree.MaxRank => "已至化境",
            _ => $"下阶气力  {cost} → {Tree.SpCost(row.Mp, rank + 1)}"
        };
        _condition.Text = $"前置  {requirement}\n{next}\n{(equipped ? "已出战" : rank == 0 ? "尚未研习" : "未出战")}";
        var block = _draft.Check(id);
        _notice.Text = block switch
        {
            StudyBlock.Element => $"需先结识{Element(element).Title}系伙伴",
            StudyBlock.Prerequisite => "前置特技尚未达成",
            StudyBlock.Points => "技能点不足",
            _ when !equipped && rank > 0 && slots.Count == Tree.Slots => "配招已满，先卸下一招",
            _ => ""
        };
        _study.Text = block == StudyBlock.Maximum ? "已满阶" : $"{(rank == 0 ? "研习" : "进阶")} · {Tree.Cost(_hero.Element, id)} 点";
        _study.Disabled = block != StudyBlock.None;
        _equip.Text = equipped ? slots.Count == 1 ? "至少保留一招" : "卸下此招" : "加入出战";
        _equip.Disabled = rank == 0 || (equipped ? slots.Count == 1 : slots.Count == Tree.Slots);
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].Disabled = i >= slots.Count;
            _slots[i].Text = i < slots.Count ? _rows[slots[i]].Name : "·";
        }
        _reset.Disabled = _draft.Spent == 0;
        _commit.Disabled = slots.SequenceEqual(_hero.Loadout) && ranks.Count == _hero.SkillRanks.Count &&
            ranks.All(p => _hero.SkillRanks.GetValueOrDefault(p.Key) == p.Value);
    }
}
