using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

// Status art belongs to the actor, not the transient FX queue that gates the turn.
/// <summary>随角色常驻的状态图层。一次施法播放完毕后，仍按单位状态显示冰封、护盾等。</summary>
internal partial class BattleStatusView : Node2D
{
    private readonly BattleUnit _unit;
    private readonly BattleFxPlayer _fx;
    private readonly Sprite2D _ice, _wall, _roots, _boundary, _goldShield;
    // 叠加在人物前方，降低亮度以保留风圈内的身体轮廓。
    private readonly Sprite2D _whirlwind = new()
    {
        Name = "Whirlwind",
        Visible = false,
        TextureFilter = TextureFilterEnum.Nearest,
        SelfModulate = new Color(1, 1, 1, 0.55f),
    };
    private readonly double _windFrameSeconds;
    private double _windElapsed;
    private Sprite2D? _stars;
    private double _starsElapsed;

    /// <summary>只跟随真实眩晕状态。技能动画收尾不清除星环，解除、到期或阵亡时立即隐藏。</summary>
    private void UpdateStars(double delta)
    {
        if (!_unit.IsAlive || !_unit.Statuses.ContainsKey(BattleStatus.Stun))
        {
            if (_stars != null) _stars.Visible = false;
            _starsElapsed = 0;
            return;
        }
        if (_stars == null)
        {
            // L10249：70x44，六帧，每帧 150 毫秒。挂在身体下，跟随受击、击退和归位。
            var actor = GetParent<BattleActorView>();
            _stars = new Sprite2D
            {
                Name = "DizzyStars",
                Texture = _fx.NamedTexture("L10249.bmp"),
                Vframes = 6,
                TextureFilter = TextureFilterEnum.Nearest,
                ZIndex = 2
            };
            actor.SkillMotion.AddChild(_stars);
        }
        _stars.Visible = true;
        _stars.Position = Vector2.Up * (GetParent<BattleActorView>().Knockdown == null ? 59 : 39);
        _stars.Frame = (int)(_starsElapsed / 0.15) % _stars.Vframes;
        _starsElapsed += delta;
    }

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
        _goldShield = Add("GoldShield", BattleFxPlayer.GoldShield);
        _goldShield.Material = fx.LightMaterial;
        _windFrameSeconds = fx.BindWhirlwind(_whirlwind);
        AddChild(_whirlwind);
    }

    /// <summary>与人物转身共用状态条件；不依赖施法者是否仍在播放技能。</summary>
    internal bool InWhirlwind => _unit.IsAlive && _unit.Statuses.ContainsKey(BattleStatus.Whirlwind);

    private Sprite2D Add(string name, int strip)
    {
        var (texture, offset) = _fx.StatusFrame(strip, _unit.Team);
        var sprite = new Sprite2D { Name = name, Visible = false, Texture = texture, Position = offset, TextureFilter = TextureFilterEnum.Nearest };
        AddChild(sprite);
        return sprite;
    }

    public override void _Process(double delta)
    {
        UpdateStars(delta);
        var actor = GetParent<BattleActorView>();
        var position = actor.Position;
        _boundary.Visible = _unit.IsAlive && _unit.HasBoundary && !_fx.IsForming(BattleFxPlayer.Boundary, position);
        _goldShield.Visible = _unit.IsAlive && _unit.HasGoldShield && !_fx.IsForming(BattleFxPlayer.GoldShield, position);
        _wall.Visible = _unit.IsAlive && _unit.HasIceWall && !_fx.IsForming(BattleFxPlayer.Wall, actor.Home);
        if (_wall.Visible)
            _wall.Position = actor.Home - position + _fx.StatusFrame(BattleFxPlayer.Wall, _unit.Team).Offset;
        _ice.Visible = _unit.IsAlive && _unit.FrozenTurns > 0 && !_fx.IsForming(BattleFxPlayer.Ice, position);
        _roots.Visible = _unit.IsAlive && _unit.Statuses.ContainsKey(BattleStatus.Roots) && !_fx.IsForming(BattleFxPlayer.Vines, position);
        _whirlwind.Visible = InWhirlwind && _windFrameSeconds > 0;
        if (_whirlwind.Visible)
        {
            _whirlwind.Frame = (int)(_windElapsed / _windFrameSeconds) % _whirlwind.Vframes;
            _windElapsed += delta;
        }
        else _windElapsed = 0;
    }
}
