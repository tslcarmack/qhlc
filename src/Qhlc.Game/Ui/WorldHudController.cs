using System;
using System.Collections.Generic;
using Godot;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Game;

/// <summary>地图上的窗口管理器，协调人物资料、装备窗口与地图输入。</summary>
public partial class WorldHudController : CanvasLayer
{
    public PlayerCharacter? Player { get; set; }
    public PlayerInventory? Inventory { get; set; }
    public IEquipCatalog? Catalog { get; set; }
    public string AssetsRoot { get; set; } = "";
    public Action? OnEquipChanged { get; set; }

    private MainStatusController? _status;
    private EquipFormController? _equip;
    private Button? _corner;
    private CampaignHud? _campaign;
    private ItemIcons _icons = null!;
    internal string Notice { get; set; } = "";
    internal Func<(bool, string)>? SaveProgress { get; set; }
    internal Action? Leave { get; set; }
    internal Action? Challenge { get; set; }
    internal Func<int, NpcCharacter>? Officer { get; set; }
    internal Action<int>? Duel { get; set; }
    internal QuestInteraction? Quests { get; set; }
    internal event Action? CancelWalk;
    internal QuestPanel? QuestPanel => _campaign?.Quests;

    public bool SuppressesMapPathing =>
        (_status is { Visible: true }) || (_equip is { Visible: true }) || _campaign?.Growth.Visible == true
        || _campaign?.Bag.Visible == true || _campaign?.Skills.Visible == true || _campaign?.Officers.Visible == true
        || QuestPanel?.Visible == true || _campaign?.Town.Visible == true;

    public override void _Ready()
    {
        _icons = new(AssetsRoot, LoadItemRows);
        if (Player?.Growth != null)
        {
            _campaign = new CampaignHud(this, Player, AssetsRoot, SaveProgress!, Notice, OpenEquip, Challenge!, Leave!,
                () => SuppressesMapPathing, Inventory!, Catalog!, _icons, () => OnEquipChanged?.Invoke(), Officer!, Duel!, Quests!);
            return;
        }
        _corner = new Button { Text = "状态", Position = new Vector2(16, 16) };
        _corner.Pressed += ToggleStatus;
        AddChild(_corner);

        var packed = GD.Load<PackedScene>("res://scenes/ui/main_Status.tscn");
        _status = packed.Instantiate<MainStatusController>();
        _status.Player = Player;
        _status.Visible = false;
        _status.OpenEquipRequested += OpenEquip;
        AddChild(_status);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.C)
            {
                ToggleStatus();
                GetViewport().SetInputAsHandled();
            }

            if (key.Keycode == Key.Escape)
            {
                if (!SuppressesMapPathing) CancelWalk?.Invoke();
                else CloseTop();
                GetViewport().SetInputAsHandled();
            }
        }
    }

    private void ToggleStatus()
    {
        if (_campaign != null)
        {
            if (_campaign.Growth.Visible || !SuppressesMapPathing) _campaign.Growth.Toggle();
            return;
        }
        if (_status is null)
            return;
        _status.Visible = !_status.Visible;
        if (_status.Visible)
        {
            _status.MoveToFront();
            _status.Refresh();
        }
    }

    private void CloseTop()
    {
        if (_campaign?.Town.Visible == true) { _campaign.Town.Back(); return; }
        if (QuestPanel?.Visible == true) { QuestPanel.Close(); return; }
        if (_campaign?.Officers.Visible == true) { _campaign.Officers.Close(); return; }
        if (_campaign?.Skills.Visible == true) { _campaign.Skills.Cancel(); return; }
        if (_campaign?.Bag.Visible == true) { _campaign.Bag.Close(); return; }
        _campaign?.Growth.Close();
        if (_equip is { Visible: true })
        {
            _equip.Hide();
            return;
        }

        if (_status is { Visible: true })
            _status.Hide();
    }

    private void OpenEquip()
    {
        EnsureEquipForm();
        if (_equip is null)
            return;

        _equip.Player = Player;
        _equip.Inventory = Inventory;
        _equip.Catalog = Catalog;
        _equip.AssetsRoot = AssetsRoot;
        _equip.Show();
        _equip.MoveToFront();
        _equip.RefreshSlots();
        _equip.FocusSlot();
    }

    private void EnsureEquipForm()
    {
        if (_equip is not null)
            return;

        var packed = GD.Load<PackedScene>("res://scenes/ui/form_Equip.tscn");
        _equip = packed.Instantiate<EquipFormController>();
        _equip.Player = Player;
        _equip.Inventory = Inventory;
        _equip.Catalog = Catalog;
        _equip.AssetsRoot = AssetsRoot;
        _equip.Icons = _icons;
        JadeUi.RevealOnOpen(_equip);
        _equip.Equipped = () =>
        {
            _status?.Refresh();
            OnEquipChanged?.Invoke();
            _campaign?.Save();
        };
        var shade = JadeUi.Veil(this);
        shade.Hide();
        AddChild(_equip);
        _equip.Hide();
        _equip.VisibilityChanged += () =>
        {
            shade.Visible = _equip.Visible;
            _campaign?.SetModal(SuppressesMapPathing);
        };
    }

    private IReadOnlyList<ItemRecord>? LoadItemRows()
    {
        if (string.IsNullOrEmpty(AssetsRoot))
        {
            GD.Print("WorldHud: no AssetsRoot; item table/icons skipped");
            return null;
        }

        try
        {
            return NtsTemplates.For(AssetsRoot).Items;
        }
        catch (Exception ex)
        {
            GD.Print($"WorldHud: ItemTable load failed: {ex.Message}");
            return null;
        }
    }
}
