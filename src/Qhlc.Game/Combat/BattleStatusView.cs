using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

// Status art belongs to the actor, not the transient FX queue that gates the turn.
/// <summary>随角色常驻的状态图层。一次施法播放完毕后，仍按单位状态显示冰封、护盾等。</summary>
internal partial class BattleStatusView : Node2D
{
    private readonly BattleUnit _unit;
    private readonly BattleFxPlayer _fx;
    private readonly Sprite2D _ice, _wall, _roots, _boundary;

    public BattleStatusView(BattleUnit unit, BattleFxPlayer fx)
    {
        Name = "Statuses";
        _unit = unit;
        _fx = fx;
        _wall = Add("IceWall", BattleFxPlayer.Wall);
        _ice = Add("Frozen", BattleFxPlayer.Ice);
        _roots = Add("Roots", BattleFxPlayer.Vines);
        _boundary = Add("Boundary", BattleFxPlayer.Boundary);
        _boundary.Material = fx.LightMaterial;
    }

    private Sprite2D Add(string name, int strip)
    {
        var (texture, offset) = _fx.StatusFrame(strip, _unit.Team);
        var sprite = new Sprite2D { Name = name, Visible = false, Texture = texture, Position = offset, TextureFilter = TextureFilterEnum.Nearest };
        AddChild(sprite);
        return sprite;
    }

    public override void _Process(double delta)
    {
        var actor = GetParent<BattleActorView>();
        var position = actor.Position;
        _boundary.Visible = _unit.IsAlive && _unit.HasBoundary && !_fx.IsForming(BattleFxPlayer.Boundary, position);
        _wall.Visible = _unit.IsAlive && _unit.HasIceWall && !_fx.IsForming(BattleFxPlayer.Wall, actor.Home);
        if (_wall.Visible)
            _wall.Position = actor.Home - position + _fx.StatusFrame(BattleFxPlayer.Wall, _unit.Team).Offset;
        _ice.Visible = _unit.IsAlive && _unit.FrozenTurns > 0 && !_fx.IsForming(BattleFxPlayer.Ice, position);
        _roots.Visible = _unit.IsAlive && _unit.Statuses.ContainsKey(BattleStatus.Roots) && !_fx.IsForming(BattleFxPlayer.Vines, position);
    }
}
