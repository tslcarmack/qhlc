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

    public bool SuppressesMapPathing =>
        (_status is { Visible: true }) || (_equip is { Visible: true });

    public override void _Ready()
    {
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
                CloseTop();
                GetViewport().SetInputAsHandled();
            }
        }
    }

    private void ToggleStatus()
    {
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
        _equip.ItemRows = LoadItemRows();
        _equip.Equipped = () =>
        {
            _status?.Refresh();
            OnEquipChanged?.Invoke();
        };
        AddChild(_equip);
        _equip.Hide();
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
            return ItemTable.Load(AssetsRoot);
        }
        catch (Exception ex)
        {
            GD.Print($"WorldHud: ItemTable load failed: {ex.Message}");
            return null;
        }
    }
}
