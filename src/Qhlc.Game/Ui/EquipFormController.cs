using System;
using Godot;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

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

    public override void _Ready()
    {
        base._Ready();
        foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
        {
            var btn = GetNode<Button>($"Content/Slot_{slot}");
            var captured = slot;
            btn.Pressed += () => OnSlotPressed(captured);
        }

        GetNode<ItemList>("Content/CandidateList").ItemSelected += OnCandidateSelected;
    }

    public void RefreshSlots()
    {
        if (Catalog is null)
            return;

        foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
        {
            var btn = GetNode<Button>($"Content/Slot_{slot}");
            btn.Icon = null;
            if (Player is not null && Player.Loadout.TryGet(slot, out var id)
                && Catalog.TryGet(id, out var it))
            {
                btn.Text = it.Name;
                TrySetIcon(btn, id);
            }
            else
                btn.Text = $"({slot})";
        }
    }

    private void OnSlotPressed(EquipmentSlot slot)
    {
        if (Inventory is null || Catalog is null)
            return;

        _picking = slot;
        var list = GetNode<ItemList>("Content/CandidateList");
        list.Clear();
        foreach (var id in Inventory.ItemIdsForSlot(Catalog, slot))
        {
            if (!Catalog.TryGet(id, out var it))
                continue;
            list.AddItem(it.Name);
            list.SetItemMetadata(list.ItemCount - 1, id);
        }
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

        var slot = _picking.Value;
        RefreshSlots();
        Equipped?.Invoke();
        OnSlotPressed(slot);
    }

    private void TrySetIcon(Button btn, int itemId)
    {
        if (ItemRows is null || !ItemTable.TryGet(ItemRows, itemId, out var row))
            return;
        if (!ItemIconResolver.TryDecode(AssetsRoot, row.IconGroup, row.IconId, out var raster))
            return;
        btn.Icon = RasterToTexture(raster);
    }

    private static ImageTexture RasterToTexture(NtsRaster raster)
    {
        var image = Image.CreateFromData(
            raster.Width,
            raster.Height,
            false,
            Image.Format.Rgba8,
            raster.Rgba);
        return ImageTexture.CreateFromImage(image);
    }
}
