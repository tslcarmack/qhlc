using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>战斗指令面板。管理技能分类、翻页和目标选择，将完成的指令交还控制器。</summary>
internal sealed class BattleCommandMenu(Battle battle, IReadOnlyDictionary<int, BattleActorView> actors,
    HBoxContainer commands, Label turn, Label hint, bool allSkills,
    Action<BattleUnit, BattleAction> submit, Action<BattleUnit> startAuto, ItemIcons icons)
{
    private Action? _cancelPrompt;

    public void ShowAutoStop(Action stop) => AddButton("停止自動", () => { stop(); Clear(); });

    /// <summary>展示当前角色的可选指令，按钮只提交选择。</summary>
    public void ShowPlayer(BattleUnit actor)
    {
        turn.Text = $"{actor.Name} 的行動";
        hint.Text = $"HP {actor.Hp}/{actor.MaxHp}  SP {actor.Sp}/{actor.MaxSp}";
        Clear();
        AddButton("攻擊", () => ShowTargets(actor, null));
        AddButton("特技", () => ShowSkills(actor));
        if (battle.CanOpenBag) AddButton("行囊", () => ShowMedicines(actor));
        if (battle.DuelChoice() is { } choice)
        {
            if (choice.Kind == BattleActionKind.Capture)
                AddButton("招降", () => ConfirmDuel(actor, choice));
            else AddButton("留手", () => submit(actor, choice)).TooltipText = "削减四分之一生命，半血后可招降";
        }
        AddButton("防禦", () => submit(actor, new BattleAction(actor.Uid, BattleActionKind.Defend)));
        AddButton("逃跑", () => submit(actor, new BattleAction(actor.Uid, BattleActionKind.Flee)));
        AddButton("自動戰鬥", () => startAuto(actor));
    }

    /// <summary>将返回与取消键指向同一层，不向战斗队列提交指令。</summary>
    internal bool CancelPrompt()
    {
        if (_cancelPrompt == null) return false;
        _cancelPrompt();
        return true;
    }

    private void ConfirmDuel(BattleUnit actor, BattleAction choice)
    {
        Clear();
        turn.Text = "招降对手，收入候补？";
        _cancelPrompt = () => ShowPlayer(actor);
        AddButton("返回", _cancelPrompt);
        AddButton("确认招降", () => submit(actor, choice));
    }

    private void ShowMedicines(BattleUnit actor)
    {
        Clear();
        var items = battle.Medicines();
        turn.Text = items.Count == 0 ? "行囊 · 暂无药品" : "行囊 · 药品";
        foreach (var item in items)
        {
            var button = AddButton($"{item.Name} ×{item.Count}", () => ConfirmMedicine(actor, item));
            button.Icon = icons.Get(item.Id);
            button.AddThemeConstantOverride("icon_max_width", 22);
            button.Disabled = item.Preview == default;
            if (button.Disabled) button.TooltipText = "当前无需恢复";
        }
        _cancelPrompt = () => ShowPlayer(actor);
        AddButton("返回", _cancelPrompt);
    }

    private void ConfirmMedicine(BattleUnit actor, BattleMedicine item)
    {
        Clear();
        var delta = item.Preview;
        turn.Text = $"{item.Name} · 生命 +{delta.Hp}  气力 +{delta.Sp}";
        _cancelPrompt = () => ShowMedicines(actor);
        AddButton("返回", _cancelPrompt);
        AddButton("服用", () => submit(actor, new(actor.Uid, BattleActionKind.Medicine, ItemId: item.Id)));
    }

    private void ShowSkills(BattleUnit actor, int? family = null, int page = 0)
    {
        Clear();
        turn.Text = $"{actor.Name} · 特技";
        var available = actor.Skills.Where(battle.Skills.ContainsKey).Select(id => battle.Skills[id].For(actor));
        if (allSkills && family is null)
        {
            foreach (var kind in available.Select(s => Family(s.Row.Kind)).Distinct().Order())
                AddButton(FamilyName(kind), () => ShowSkills(actor, kind));
            AddButton("返回", () => ShowPlayer(actor));
            return;
        }
        var skills = (family.HasValue ? available.Where(s => Family(s.Row.Kind) == family).OrderBy(s => s.Row.Id) : available).ToArray();
        var size = skills.Length > 7 ? 5 : 7;
        var pages = (skills.Length + size - 1) / size;
        if (family.HasValue) turn.Text += $" · {FamilyName(family.Value)}  {page + 1}/{pages}";
        if (pages > 1) AddPageButton("<", () => ShowSkills(actor, family, (page + pages - 1) % pages));
        foreach (var skill in skills.Skip(page * size).Take(size))
        {
            var cost = actor.SpCost(skill);
            var button = AddButton($"{skill.Row.Name} {cost}", () => ShowTargets(actor, skill, back: () => ShowSkills(actor, family, page)));
            button.SetMeta("skill_id", skill.Row.Id);
            button.Disabled = actor.Sp < cost || battle.TargetCandidates(actor, skill).Count == 0;
            button.TooltipText = $"{skill.Row.Id} {skill.Row.Name}  {skill.Level} 級  {cost} SP  最多 {skill.TargetCount} 人\n{skill.Row.Description}";
            if (skill.StatusTurns is int turns) button.TooltipText += $"\n持續 {turns} 回合";
            if (skill.StatusCharges is int charges) button.TooltipText += $"  最多 {charges} 次";
            if (skill.StatusProbability is double chance) button.TooltipText += $"  成功率 {chance:P0}";
        }
        if (pages > 1) AddPageButton(">", () => ShowSkills(actor, family, (page + 1) % pages));
        AddButton("返回", () => { if (family.HasValue) ShowSkills(actor); else ShowPlayer(actor); });
    }

    private static int Family(int kind) => kind is 1 or 2 or 3 or 4 or 16 or 18 or 19 ? kind : 0;
    private static string FamilyName(int kind) => kind switch
    {
        1 => "地系",
        2 => "水系",
        3 => "火系",
        4 => "風系",
        16 => "武將",
        18 => "光系",
        19 => "暗系",
        _ => "其他",
    };

    /// <summary>按规则提供的候选列表分页，选中后提交单位编号。</summary>
    private void ShowTargets(BattleUnit actor, BattleSkill? skill, int page = 0, Action? back = null)
    {
        Clear();
        turn.Text = $"{actor.Name} · {skill?.Row.Name ?? "攻擊"} · 選擇目標";
        var candidates = battle.TargetCandidates(actor, skill);
        var pages = (candidates.Count + BattleFormation.Columns - 1) / BattleFormation.Columns;
        for (var i = 0; i < candidates.Count; i++)
        {
            var target = candidates[i];
            var kind = skill == null ? BattleActionKind.Attack : BattleActionKind.Skill;
            void Pick() => submit(actor, new BattleAction(actor.Uid, kind, skill?.Row.Id, [target.Uid]));
            actors[target.Uid].TargetAction = Pick;
            if (i / BattleFormation.Columns == page)
            {
                var caption = pages > 1 ? $"{target.Slot + 1} {target.Name}" : $"{target.Name}  {target.Hp}/{target.MaxHp}";
                var tooltip = $"{target.Name}  HP {target.Hp}/{target.MaxHp}";
                if (skill != null)
                {
                    var preview = battle.PreviewSkillTargets(new(actor.Uid, kind, skill.Row.Id, [target.Uid]));
                    tooltip += "\n" + string.Join("、", preview.Select(u => u.Name));
                }
                AddButton(caption, Pick).TooltipText = tooltip;
            }
        }
        if (pages > 1) AddButton($"{page + 1}/{pages} >", () => ShowTargets(actor, skill, (page + 1) % pages, back));
        AddButton("返回", back ?? (() => ShowPlayer(actor)));
    }

    private void AddPageButton(string text, Action callback)
    {
        var button = AddButton(text, callback);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        button.CustomMinimumSize = new Vector2(32, 31);
        button.TooltipText = text == "<" ? "上一頁" : "下一頁";
    }

    private Button AddButton(string text, Action callback)
    {
        var button = new Button
        {
            Text = text,
            ClipText = true,
            TooltipText = text,
            CustomMinimumSize = new Vector2(0, 31),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.Pressed += callback;
        commands.AddChild(button);
        return button;
    }

    /// <summary>切页或提交指令前移除旧按钮和点选回调。</summary>
    public void Clear()
    {
        _cancelPrompt = null;
        foreach (var child in commands.GetChildren()) { commands.RemoveChild(child); child.QueueFree(); }
        foreach (var view in actors.Values) view.TargetAction = null;
    }
}
