using Godot;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>六维分配的临时草稿。关闭即放弃改动，仅确认按钮调用角色提交逻辑。</summary>
internal sealed class GrowthPanel
{
    private readonly PlayerCharacter _hero;
    private readonly HeroGrowth _growth;
    private readonly Control _panel;
    private readonly VitalRibbon _health;
    private readonly VitalRibbon _energy;
    private readonly HeroFigure _portrait;
    private readonly string _assetsRoot;
    private readonly Label _overview;
    private readonly Label _balance;
    private readonly Button _commit;
    private readonly Button _reset;
    private readonly Button _close;
    private readonly int[] _added = new int[6];
    private readonly List<(Label Value, Button Minus, Button Plus)> _rows = [];

    internal bool Visible => _panel.Visible;

    internal GrowthPanel(Control parent, PlayerCharacter hero, string assetsRoot, Action committed, Action visibilityChanged)
    {
        _hero = hero;
        _growth = hero.Growth!;
        _assetsRoot = assetsRoot;
        _panel = Veil(parent);
        var sheet = Sheet(_panel, "GrowthPanel", new Vector2(656, 458));
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        Text(sheet, "人物志", 33, 18, 170, 34, Gold, true);
        _close = JadeUi.Action(sheet, "CloseGrowth", "×", 584, 24, 36, Close, Ink, 34);
        _close.TooltipText = "关闭";
        Rule(sheet, 33, 74, 590);
        Rule(sheet, 232, 90, 1, height: 335);
        _overview = Text(sheet, "", 177, 26, 406, 17, Muted);
        _overview.Name = "GrowthSummary";
        Text(sheet, hero.Name, 16, 91, 209, hero.Name.Length > 7 ? 18 : 26, Ivory, true, true);
        _portrait = new HeroFigure(sheet, 39, 149, 166);
        Text(sheet, $"{Element(_growth.Element).Title}系   ·   等级 {_growth.Level}", 26, 322, 190, 19,
            Element(_growth.Element).Color, centered: true);
        _health = new(sheet, 40, 369, 163, false);
        _energy = new(sheet, 40, 395, 163, true);
        _balance = Text(sheet, "", 256, 89, 350, 19, Gold);
        _balance.Name = "Points";
        string[] labels = ["力量", "知力", "体质", "能量", "防御", "敏捷"];
        string[] effects = ["物攻", "法攻", "生命", "气力", "减伤", "速度"];
        for (var i = 0; i < labels.Length; i++)
        {
            var index = i;
            var y = 134 + i * 41;
            Rule(sheet, 256, y + 33, 363, "c19c613d");
            Text(sheet, labels[i], 256, y, 50, 19);
            Text(sheet, effects[i], 316, y + 2, 58, 15, Muted);
            var value = Text(sheet, "", 382, y, 144, 18, Gold);
            value.Name = $"Stat{i}";
            Button Adjust(string id, string caption, int x, int change) =>
                JadeUi.Action(sheet, id + index, caption, x, y - 2, 36, () =>
                {
                    _added[index] += change;
                    Refresh();
                    // 用完点数或撤销最后一点时，当前按钮被禁用，焦点留在同一属性行。
                    var row = _rows[index];
                    if (change > 0 && row.Plus.Disabled) row.Minus.GrabFocus();
                    if (change < 0 && row.Minus.Disabled) row.Plus.GrabFocus();
                }, change > 0 ? Jade : Ink, height: 32);
            _rows.Add((value, Adjust("Minus", "−", 534, -1), Adjust("Plus", "+", 582, 1)));
        }
        _reset = JadeUi.Action(sheet, "ResetPoints", "重置预览", 254, 389, 165, Reset, "405e5b");
        _commit = JadeUi.Action(sheet, "CommitPoints", "确认加点", 428, 389, 193, () =>
        {
            if (!_hero.TryAllocate(Proposed())) return;
            Reset();
            committed();
        });
        Close();
        _panel.VisibilityChanged += visibilityChanged;
    }

    /// <summary>每次打开都用已保存的分配重建草稿，零点时焦点落在关闭按钮。</summary>
    internal void Toggle()
    {
        if (Visible) { Close(); return; }
        _portrait.Refresh(_assetsRoot, _hero);
        Reset();
        _panel.Show();
        _panel.MoveToFront();
        FocusAvailableAction();
    }

    private void FocusAvailableAction() => (_growth.FreePoints > 0 ? _rows[0].Plus : _close).GrabFocus();

    internal void Close() => _panel.Hide();

    private StatPoints Proposed()
    {
        var s = _growth.Spent;
        return new(s.Strength + _added[0], s.Intellect + _added[1], s.Vitality + _added[2],
            s.Energy + _added[3], s.Defense + _added[4], s.Agility + _added[5]);
    }

    private void Reset()
    {
        Array.Clear(_added);
        Refresh();
        if (_panel.IsVisibleInTree()) FocusAvailableAction();
    }

    private void Refresh()
    {
        var s = _hero.Preview(Proposed());
        var remaining = _growth.FreePoints - _added.Sum();
        var xp = _growth.NextLevelXp == 0 ? "满级" : $"{_growth.Experience}/{_growth.NextLevelXp}";
        _overview.Text = $"经验 {xp}     铜钱 {_growth.Coins}     技能点 {_growth.SkillPoints}";
        _balance.Text = $"剩余属性点  {remaining}";
        _health.Show(s.Hp, s.MaxHp);
        _energy.Show(s.Sp, s.MaxSp);
        int[] values = [s.Atk, s.Intel, s.MaxHp, s.MaxSp, s.Def, s.Agi];
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.Minus.Disabled = _added[i] == 0;
            row.Plus.Disabled = remaining == 0;
            row.Value.Text = _added[i] == 0 ? values[i].ToString() : $"{values[i]}   (+{_added[i]} 点)";
        }
        _commit.Disabled = _reset.Disabled = remaining == _growth.FreePoints;
    }
}
