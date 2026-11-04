using System;
using Godot;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Game;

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
        GD.Print("WorldHud: OpenEquip (Task 8)");
    }
}

// Task 8: full implementation moves to EquipFormController.cs
public partial class EquipFormController : SkinWindow;
