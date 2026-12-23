using Godot;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>行囊只保留分类与当前物品号。预览不试穿、不扣库存，确认后从正式背包刷新。</summary>
internal sealed class BagPanel
{
    private readonly PlayerCharacter _hero;
    private readonly PlayerInventory _bag;
    private readonly IEquipCatalog _catalog;
    private readonly ItemIcons _icons;
    private readonly Func<bool> _save;
    private readonly Action _changed;
    private readonly Control _veil;
    private readonly ItemList _items;
    private readonly Button _medicineTab;
    private readonly Button _gearTab;
    private readonly Button _apply;
    private readonly Label _title;
    private readonly Label _detail;
    private readonly Label _notice;
    private readonly Label _empty;
    private readonly TextureRect _image;
    private readonly VitalRibbon _health;
    private readonly VitalRibbon _energy;
    private bool _gear;
    private int _selected;

    internal bool Visible => _veil.Visible;

    internal BagPanel(Control parent, PlayerCharacter hero, PlayerInventory bag, IEquipCatalog catalog,
        ItemIcons icons, Func<bool> save, Action changed, Action visibilityChanged)
    {
        _hero = hero;
        _bag = bag;
        _catalog = catalog;
        _icons = icons;
        _save = save;
        _changed = changed;
        _veil = Veil(parent);
        var sheet = Sheet(_veil, "BagPanel", new(700, 454));
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        Motif(sheet, "bag", 34, 29, 30, 30, Gold);
        Text(sheet, "行  囊", 76, 20, 132, 32, Gold, true);
        Text(sheet, $"铜钱  {hero.Growth!.Coins}", 481, 30, 140, 17, Gold, centered: true);
        JadeUi.Action(sheet, "CloseBag", "×", 629, 26, 36, Close, Ink, 34).TooltipText = "关闭";
        Rule(sheet, 32, 75, 636);
        Rule(sheet, 390, 94, 1, height: 323);
        _medicineTab = JadeUi.Action(sheet, "BagMedicine", "药品", 33, 91, 164, () => ShowTab(false));
        _gearTab = JadeUi.Action(sheet, "BagGear", "装备", 202, 91, 164, () => ShowTab(true));
        _items = new ItemList
        {
            Name = "BagItems",
            Position = new(33, 143),
            Size = new(338, 275),
            IconMode = ItemList.IconModeEnum.Top,
            FixedIconSize = new(44, 44),
            FixedColumnWidth = 98,
            MaxColumns = 3,
            SameColumnWidth = true
        };
        Type(_items, 16);
        _items.AddThemeStyleboxOverride("panel", Box("0c1a1c88"));
        _items.AddThemeStyleboxOverride("selected", Box("683528", Gold));
        _items.AddThemeStyleboxOverride("selected_focus", Box("683528", Gold));
        _items.AddThemeStyleboxOverride("focus", Box("00000000", "907852"));
        _items.AddThemeColorOverride("font_color", new Color(Ivory));
        _items.AddThemeConstantOverride("v_separation", 12);
        _items.AddThemeConstantOverride("h_separation", 10);
        sheet.AddChild(_items);
        _empty = Text(sheet, "", 33, 244, 338, 19, Muted, centered: true);
        _image = Motif(sheet, "bag", 497, 88, 78, 78);
        _title = Text(sheet, "", 402, 163, 266, 23, Gold, true, true);
        _title.Name = "BagTitle";
        _detail = Text(sheet, "", 404, 200, 262, 17, Ivory, centered: true);
        _detail.Name = "BagDetail";
        _detail.Size = new(262, 70);
        _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _health = new(sheet, 429, 281, 210, false);
        _energy = new(sheet, 429, 306, 210, true);
        _notice = Text(sheet, "", 400, 331, 272, 16, Gold, centered: true);
        _notice.Name = "BagNotice";
        _items.ItemSelected += index => { _notice.Text = ""; Select((int)index); };
        _apply = JadeUi.Action(sheet, "ApplyItem", "", 433, 370, 205, Apply, height: 47, size: 22);
        _veil.Hide();
        _veil.VisibilityChanged += visibilityChanged;
    }

    /// <summary>进入行囊时重新读取其他窗口可能已修改的库存。</summary>
    internal void Open()
    {
        _veil.Show();
        _veil.MoveToFront();
        ShowTab(false);
    }

    internal void Close() => _veil.Hide();

    private void ShowTab(bool gear)
    {
        _gear = gear;
        _notice.Text = "";
        _selected = 0;
        Style(_medicineTab, gear ? Ink : Red);
        Style(_gearTab, gear ? Red : Ink);
        Refresh();
    }

    private void Refresh()
    {
        _items.Clear();
        var selected = 0;
        foreach (var (id, count) in _bag.Entries)
        {
            string name;
            if (_gear && _catalog.TryGet(id, out var gear))
            {
                name = gear.Name;
            }
            else if (!_gear && Medicine.All.FirstOrDefault(m => m.Id == id) is { } medicine)
            {
                name = medicine.Name;
            }
            else continue;
            var index = _items.AddItem(count > 1 ? $"{name} ×{count}" : name, _icons.Get(id));
            _items.SetItemMetadata(index, id);
            _items.SetItemTooltip(index, $"{name} ×{count}");
            if (_selected == id) selected = index;
        }
        _empty.Visible = _items.ItemCount == 0;
        _empty.Text = _gear ? "暂无备用装备" : "暂无药品";
        if (_empty.Visible)
            (_gear ? _gearTab : _medicineTab).GrabFocus();
        else
        {
            _items.Select(selected);
            _items.GrabFocus();
            _items.EnsureCurrentIsVisible();
        }
        Select(_empty.Visible ? -1 : selected);
    }

    /// <summary>由稳定物品号建立预览，使用角色装备生效后的上限。</summary>
    private void Select(int index)
    {
        _selected = index < 0 ? 0 : (int)_items.GetItemMetadata(index);
        var s = _hero.EffectiveStats();
        _health.Show(s.Hp, s.MaxHp);
        _energy.Show(s.Sp, s.MaxSp);
        _apply.Disabled = true;
        _apply.Text = _gear ? "穿戴" : "服用";
        _image.Texture = index < 0 ? Art("bag") : _items.GetItemIcon(index);
        _image.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        _image.Modulate = index < 0 ? new Color(Muted) : Colors.White;
        _title.Text = _detail.Text = "";
        if (index < 0) return;
        if (_gear && _catalog.TryGet(_selected, out var candidate))
        {
            var diff = EquipSwap.Compare(_hero, _catalog, candidate);
            _title.Text = candidate.Name;
            _detail.Text = $"已穿戴  {diff.Current ?? "无"}\n攻击 {diff.Attack:+0;-0;0}   防御 {diff.Defense:+0;-0;0}   生命 {diff.MaxHp:+0;-0;0}";
            _apply.Disabled = false;
        }
        else if (Medicine.All.FirstOrDefault(m => m.Id == _selected) is { } item)
        {
            var preview = item.Preview(_bag, s.Hp, s.MaxHp, s.Sp, s.MaxSp);
            _title.Text = $"{item.Name}  ×{_bag.CountOf(item.Id)}";
            _detail.Text = $"每份恢复  {Describe(item.Hp, item.Sp)}\n" +
                (preview == default ? "当前无需恢复" : $"本次恢复  {Describe(preview.Hp, preview.Sp)}");
            _apply.Disabled = preview == default;
        }
        _title.TooltipText = _title.Text;
        _detail.TooltipText = _detail.Text;
    }

    private static string Describe(int hp, int sp) => string.Join("   ", new[]
        { hp > 0 ? $"生命 +{hp}" : null, sp > 0 ? $"气力 +{sp}" : null }.Where(t => t != null));

    /// <summary>只在确认时调用玩法层；保存失败保留内存进度，不自动重复服药。</summary>
    private void Apply()
    {
        if (_apply.Disabled || _selected == 0) return;
        string message;
        if (_gear)
        {
            if (!EquipSwap.TryEquipFromBag(_hero, _bag, _catalog, _selected, out _))
            {
                _notice.Text = "穿戴失败";
                return;
            }
            _changed();
            message = $"已穿戴  {_title.Text}";
        }
        else
        {
            var change = _hero.UseMedicine(_bag, _selected);
            if (change == default) return;
            message = Describe(change.Hp, change.Sp);
        }
        var saved = _save();
        Refresh();
        _notice.Text = saved ? message : "已生效，存档失败，请重试保存";
    }
}
