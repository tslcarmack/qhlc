using Godot;
using Qhlc.Player.Public;

namespace Qhlc.Game;

public partial class MainStatusController : SkinWindow
{
    public PlayerCharacter? Player { get; set; }

    [Signal]
    public delegate void OpenEquipRequestedEventHandler();

    private Label? _stats;

    public override void _Ready()
    {
        base._Ready();
        _stats = GetNode<Label>("Content/StatsLabel");
        GetNode<Button>("Content/BtnEquip").Pressed += () =>
            EmitSignal(SignalName.OpenEquipRequested);
        GetNode<Button>("Content/BtnBag").Disabled = true;
        GetNode<Button>("Content/BtnPk").Disabled = true;
        Refresh();
    }

    public void Refresh()
    {
        if (Player is null || _stats is null)
            return;
        var s = Player.EffectiveStats();
        _stats.Text = $"HP {s.Hp}/{s.MaxHp}  ATK {s.Atk}  DEF {s.Def}";
    }
}
