using System;
using Godot;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>装备窗口。按槽位筛选背包物品，选定后交给换装逻辑并刷新界面。</summary>
public partial class EquipFormController : SkinWindow
{
    public PlayerCharacter? Player { get; set; }
    public PlayerInventory? Inventory { get; set; }
    public IEquipCatalog? Catalog { get; set; }
    public IReadOnlyList<ItemRecord>? ItemRows { get; set; }
    public string AssetsRoot { get; set; } = "";
    public Action? Equipped { get; set; }

    // 当前正在挑选替换物品的装备槽。
    private EquipmentSlot? _picking;
    private Label _category = null!;
    private Label _empty = null!;
    private Label _stats = null!;
    private Label _current = null!;
    private HeroFigure _figure = null!;

    /// <summary>开窗时从上次查看的槽位开始浏览；换装刷新时不抢候选列表的焦点。</summary>
    internal void FocusSlot() => GetNode<Button>($"Content/Slot_{_picking ?? EquipmentSlot.Weapon}").GrabFocus();

    private static string SlotName(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.Head => "头盔",
        EquipmentSlot.Body => "衣甲",
        EquipmentSlot.Weapon => "兵器",
        EquipmentSlot.Wrist => "护腕",
        EquipmentSlot.Shoes => "战靴",
        EquipmentSlot.Accessory => "佩饰",
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public override void _Ready()
    {
        base._Ready();
        var frame = Sheet(this, "Frame", Size);
        MoveChild(frame, 0);
        Text(frame, "武  备", 34, 19, 175, 32, Gold, true);
        Rule(frame, 34, 73, 636);
        Rule(frame, 419, 94, 1, height: 322);
        _figure = new HeroFigure(frame, 122, 137, 193);
        _stats = Text(frame, "", 40, 389, 357, 17, Ivory, centered: true);
        _current = Text(frame, "", 111, 333, 216, 17, Gold, centered: true);
        Style(GetNode<Button>("CloseButton"), Ink);
        _category = Text(frame, "", 440, 94, 230, 21, Gold);
        var list = GetNode<ItemList>("Content/CandidateList");
        Type(list, 18);
        list.AddThemeStyleboxOverride("panel", Box("0e191c", "78664a"));
        list.AddThemeStyleboxOverride("selected", Box(Jade));
        list.AddThemeStyleboxOverride("selected_focus", Box(Jade));
        list.AddThemeStyleboxOverride("focus", Box("00000000", Gold));
        list.AddThemeColorOverride("font_color", new Color(Ivory));
        list.AddThemeConstantOverride("v_separation", 8);
        _empty = Text(list, "囊中暂无此类装备", 4, 105, 220, 17, Muted, centered: true);
        foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
        {
            var btn = GetNode<Button>($"Content/Slot_{slot}");
            Text(frame, SlotName(slot), (int)btn.Position.X, (int)btn.Position.Y + 59, 60, 17, Gold, centered: true);
            Style(btn, Ink, 23);
            btn.IconAlignment = HorizontalAlignment.Center;
            btn.AddThemeConstantOverride("icon_max_width", 32);
            btn.AddThemeStyleboxOverride("hover", Box("314f50", Gold));
            var captured = slot;
            btn.Pressed += () => OnSlotPressed(captured);
        }

        GetNode<ItemList>("Content/CandidateList").ItemSelected += OnCandidateSelected;
    }

    /// <summary>开窗及换装成功后重建槽位和候选列表，不沿用上次的物品行号。</summary>
    public void RefreshSlots()
    {
        if (Catalog is null || Player is null)
            return;
        _figure.Refresh(AssetsRoot, Player);
        var stats = Player.EffectiveStats();
        _stats.Text = $"攻击 {stats.Atk}    防御 {stats.Def}    生命 {stats.MaxHp}";

        foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
        {
            var btn = GetNode<Button>($"Content/Slot_{slot}");
            btn.Icon = null;
            btn.SetMeta("item_id", 0);
            if (Player.Loadout.TryGet(slot, out var id)
                && Catalog.TryGet(id, out var it))
            {
                btn.SetMeta("item_id", id);
                btn.Icon = IconFor(id);
                btn.Text = btn.Icon == null ? SlotName(slot) : "";
                btn.TooltipText = it.Name;
            }
            else
            {
                btn.Text = "+";
                btn.TooltipText = SlotName(slot) + " · 未装备";
            }
        }
        OnSlotPressed(_picking ?? EquipmentSlot.Weapon);
    }

    private void OnSlotPressed(EquipmentSlot slot)
    {
        if (Inventory is null || Catalog is null)
            return;

        _picking = slot;
        _category.Text = $"行囊  ·  {SlotName(slot)}";
        _current.Text = GetNode<Button>($"Content/Slot_{slot}").TooltipText;
        foreach (var current in Enum.GetValues<EquipmentSlot>())
            GetNode<Button>($"Content/Slot_{current}").AddThemeStyleboxOverride("normal",
                current == slot ? Box("613125", Gold) : Box("112127", "806d4d"));
        var list = GetNode<ItemList>("Content/CandidateList");
        list.Clear();
        foreach (var id in Inventory.ItemIdsForSlot(Catalog, slot))
        {
            if (!Catalog.TryGet(id, out var it))
                continue;
            list.AddItem(it.Name, IconFor(id));
            list.SetItemMetadata(list.ItemCount - 1, id);
        }
        _empty.Visible = list.ItemCount == 0;
    }

    /// <summary>将背包选择交给换装逻辑，成功后通知外层刷新人物。</summary>
    private void OnCandidateSelected(long index)
    {
        if (_picking is null || Player is null || Inventory is null || Catalog is null)
            return;

        if (index < 0)
            return;

        var id = (int)GetNode<ItemList>("Content/CandidateList").GetItemMetadata((int)index);
        if (!EquipSwap.TryEquipFromBag(Player, Inventory, Catalog, id, out var err))
        {
            GD.PrintErr(err);
            return;
        }

        RefreshSlots();
        Equipped?.Invoke();
    }

    private ImageTexture? IconFor(int itemId)
    {
        if (ItemRows is null || !ItemTable.TryGet(ItemRows, itemId, out var row))
            return null;
        if (!ItemIconResolver.TryDecode(AssetsRoot, row.IconGroup, row.IconId, out var raster))
            return null;
        return RasterToTexture(raster);
    }

    private static ImageTexture RasterToTexture(NtsRaster raster)
    {
        using var image = Image.CreateFromData(
            raster.Width,
            raster.Height,
            false,
            Image.Format.Rgba8,
            raster.Rgba);
        return ImageTexture.CreateFromImage(image);
    }
}
