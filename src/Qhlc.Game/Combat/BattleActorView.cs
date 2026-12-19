using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Player.Public;

namespace Qhlc.Game;

/// <summary>一个战斗单位的显示节点。维护站位、人物动作、血条和状态图层。</summary>
public partial class BattleActorView : Node2D
{
    private const int FootY = 29;
    private const double Fps = 10;
    private readonly string _root;
    private readonly AppearanceLayers _layers;
    private readonly Node2D _body = new();
    /// <summary>技能临时改变姿态的子节点，归位时恢复，不影响阵位。</summary>
    internal Node2D SkillMotion { get; } = new();
    /// <summary>当前阵位在战场中的局部坐标，动作结束后角色回到这里。</summary>
    public Vector2 Home { get; private set; }
    private Vector2 _from, _destination;
    private double _travel, _duration;
    private int _walk;
    private readonly Button _pick = new() { Flat = true, FocusMode = Control.FocusModeEnum.None,
        Position = new(-43, -108), Size = new(86, 118), Visible = false, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
    private readonly BattleUnit _unit;
    private readonly Sprite2D _sprite;
    private readonly ProgressBar _hp;
    private readonly Color _teamTint;
    private int _sequence = 16;
    private int _frames = 1;
    private int _frame = -1;
    private double _elapsed;
    private int _pose = 16;
    private double _poseTime;
    private readonly Dictionary<(int, int), (Texture2D Texture, Vector2 Offset)> _cache = new();
    private bool _active;
    public bool Active { get => _active; set { _active = value; QueueRedraw(); } }
    private Action? _targetAction;
    public Action? TargetAction
    {
        set { _targetAction = value; _pick.Visible = value != null; }
    }

    public BattleActorView(string root, AppearanceLayers layers, BattleUnit unit, BattleFxPlayer fx)
    {
        _root = root;
        _layers = layers;
        _unit = unit;
        Name = $"Actor_{unit.Uid}";
        var enemy = unit.Team == 1;
        _teamTint = enemy ? new Color("ffba9f") : new Color("adf6ee");
        AddChild(_body);
        _sprite = new Sprite2D { Centered = false, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        _body.AddChild(SkillMotion);
        SkillMotion.AddChild(_sprite);
        AddChild(new BattleStatusView(unit, fx));
        var name = new Label
        {
            Name = "UnitName", Text = unit.Name, Position = new Vector2(-48, -88), Size = new Vector2(96, 18),
            VerticalAlignment = VerticalAlignment.Center, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        name.AddThemeFontSizeOverride("font_size", 14);
        name.AddThemeColorOverride("font_color", new Color("ffff80"));
        name.AddThemeColorOverride("font_shadow_color", Colors.Black);
        name.AddThemeConstantOverride("shadow_offset_x", 1);
        name.AddThemeConstantOverride("shadow_offset_y", 1);
        AddChild(name);
        _hp = new ProgressBar
        {
            Name = "Health", ShowPercentage = false, Position = new Vector2(-20, -93), MouseFilter = Control.MouseFilterEnum.Ignore,
            MinValue = 0, MaxValue = Math.Max(1, unit.MaxHp), Value = unit.Hp,
        };
        var track = new StyleBoxFlat { BgColor = new Color("262024"), BorderColor = new Color("311611"), AntiAliasing = false };
        track.SetBorderWidthAll(1);
        _hp.AddThemeStyleboxOverride("background", track);
        _hp.AddThemeStyleboxOverride("fill", new StyleBoxFlat
        {
            BgColor = new Color("df1718"), BorderColor = new Color("ff9990"), BorderWidthTop = 1, AntiAliasing = false,
            ExpandMarginLeft = -1, ExpandMarginRight = -1, ExpandMarginTop = -1, ExpandMarginBottom = -1,
        });
        AddChild(_hp);
        _hp.Size = new Vector2(40, 5);
        _pick.Pressed += () => _targetAction?.Invoke();
        AddChild(_pick);
        SetSequence(16 + unit.Team);
    }

    public void SetHome(Vector2 home)
    {
        if (_duration == 0 && Position == Home) Position = home;
        Home = home;
    }

    public void MoveTo(Vector2 destination, double seconds)
    {
        _from = Position;
        _destination = destination;
        _duration = seconds;
        _travel = 0;
        var delta = destination - Position;
        _walk = JmaFacing.WalkSeqForDirection(delta.X, delta.Y);
    }

    internal Node2D Body => _body;
    internal float SpriteHeight => _sprite.Texture?.GetHeight() ?? 0;

    internal double PoseDuration(BattlePose pose) =>
        NtsJma.TryGetSeqFrameCount(_root, _layers.BodyBlockId, (int)pose + _unit.Team, _layers.WeaponBlockId, out var count)
            ? count / Fps : 0;

    // The model has already resolved every hit. Only the visual bar advances in steps.
    internal void ShowHealthChange(int damage) => _hp.Value -= damage;

    internal void PlayAction(BattlePose pose, double seconds)
    {
        _poseTime = seconds;
        _pose = (int)pose;
    }

    internal void RestartStrike(bool reverseFacing, double seconds)
    {
        PlayAction(BattlePose.Strike, seconds);
        if (reverseFacing) _pose += 1 - 2 * _unit.Team;
        _elapsed = 0;
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.34f));
        DrawCircle(Vector2.Zero, 32, new Color(0, 0, 0, 0.36f));
        if (_targetAction != null || Active)
            DrawArc(Vector2.Zero, 34, 0, Mathf.Tau, 48, _targetAction != null ? _teamTint : Colors.Gold, 4, true);
        DrawSetTransform(Vector2.Zero);
    }

    public void Tick(double clock, double delta)
    {
        if (_duration > 0)
        {
            _travel += delta;
            Position = _from.Lerp(_destination, (float)Math.Min(_travel / _duration, 1));
            if (_travel >= _duration)
            {
                Position = _destination;
                _duration = 0;
            }
        }
        _poseTime -= delta;
        _elapsed += delta;
        var pose = !_unit.IsAlive ? (int)BattlePose.Down : _poseTime > 0 ? _pose
            : _unit.Statuses.ContainsKey(BattleStatus.Whirlwind) ? (int)BattlePose.Airborne
            : _unit.Defending || _unit.CannotAct ? (int)BattlePose.Held : (int)BattlePose.Idle;
        var sequence = _duration > 0 && _unit.IsAlive ? _walk : pose + _unit.Team;
        if (_sequence != sequence) SetSequence(sequence);
        var next = _duration > 0 ? (int)(_travel * Fps) % _frames
            : pose == 16 ? (int)(clock * Fps) % _frames : Math.Min((int)(_elapsed * Fps), _frames - 1);
        if (_frame != next) { _frame = next; ApplyFrame(); }
        _pick.TooltipText = $"{_unit.Name}  HP {_unit.Hp}/{_unit.MaxHp}  SP {_unit.Sp}/{_unit.MaxSp}";
        if (_unit.Leader) _pick.TooltipText += "  隊長";
        if (!_unit.IsAlive) _pick.TooltipText += "  倒地";
        else if (_unit.Defending) _pick.TooltipText += "  防禦";
        foreach (var (id, turns) in _unit.Statuses)
            _pick.TooltipText += $"\n{_unit.StatusName(id)}  {turns} 回合";
        _sprite.Modulate = !_unit.IsAlive ? Colors.Gray : _unit.FrozenTurns > 0 ? new Color("e1f6ff") : _unit.Team == 0 ? Colors.White : new Color("ffb59e");
        _body.Scale = Vector2.One * (_unit.Statuses.ContainsKey(BattleStatus.Weaken) ? 0.74f : 1f);
        if (_unit.Statuses.ContainsKey(BattleStatus.Hidden)) _sprite.Modulate = new Color(_sprite.Modulate, 0.4f);
        QueueRedraw();
    }

    private void SetSequence(int sequence)
    {
        if (!NtsJma.TryGetSeqFrameCount(_root, _layers.BodyBlockId, sequence, _layers.WeaponBlockId, out _frames) || _frames < 1) _frames = 1;
        _elapsed = 0;
        _sequence = sequence;
        _frame = -1;
    }

    private void ApplyFrame()
    {
        if (!_cache.TryGetValue((_sequence, _frame), out var frame))
        {
            if (!NtsJma.TrySynthesizeFrame(_root, _layers.BodyBlockId, _sequence, _frame, _layers.WeaponBlockId,
                    out var raster, out var ox, out var oy)) return;
            using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
            frame = (ImageTexture.CreateFromImage(image), new Vector2(-ox, FootY - oy));
            _cache[(_sequence, _frame)] = frame;
        }
        _sprite.Texture = frame.Texture;
        _sprite.Position = frame.Offset;
    }

}
