using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Player.Public;

namespace Qhlc.Game;

/// <summary>一个战斗单位的显示节点。维护站位、人物动作、血条和状态图层。己方按身体块分层合成；<c>NpcBlockId&gt;0</c> 时播放 001 整图。</summary>
public partial class BattleActorView : Node2D
{
    /// <summary>战斗节点原点在脚底；JMA 实体原点在脚底下方 29 像素。</summary>
    private const int FootY = 29;
    private const double Fps = 10;
    private readonly string _root;
    private readonly AppearanceLayers _layers;
    private readonly Node2D _body = new();
    /// <summary>技能临时改变姿态的子节点，归位时恢复，不影响阵位。</summary>
    internal Node2D SkillMotion { get; } = new();
    internal int Team => _unit.Team;
    internal int Slot => _unit.Slot;
    internal bool Alive => _unit.IsAlive;
    /// <summary>击飞时由技能时间轴指定倒地方向和动作进度（秒），换向不重播起始帧。归位时清空。</summary>
    internal (bool FaceRight, double Seconds)? Knockdown { get; set; }
    /// <summary>当前阵位在战场中的局部坐标，动作结束后角色回到这里。</summary>
    public Vector2 Home { get; private set; }
    private Vector2 _from, _destination;
    private double _travel, _duration;
    private int _walk;
    private readonly Button _pick = new()
    {
        Flat = true,
        FocusMode = Control.FocusModeEnum.None,
        Position = new(-43, -108),
        Size = new(86, 118),
        Visible = false,
        MouseDefaultCursorShape = Control.CursorShape.PointingHand
    };
    private readonly BattleUnit _unit;
    private readonly Sprite2D _sprite;
    // 分身只共享当前帧纹理，不创建额外可选中单位；躲避消耗状态后立即隐藏。
    private readonly List<Sprite2D> _clones = [];
    private readonly BattleStatusView _statuses;
    private readonly ProgressBar _hp;
    private readonly Color _teamTint;
    /// <summary>实际取帧用的播放槽。NPC 缺槽回退后可能与 Tick 请求槽不同。</summary>
    private int _sequence = 16;
    /// <summary>Tick 最近一次请求的槽。用来判断是否需要重新解析，避免回退后每帧重入 SetSequence。</summary>
    private int _requestedSequence = 16;
    /// <summary>当前播放是否走 001 整图。与分层回退共用缓存时靠此区分锚点约定。</summary>
    private bool _usingNpcWholeImage;
    private int _frames = 1;
    private int _frame = -1;
    private double _elapsed;
    private int _pose = 16;
    private double _poseTime;
    private readonly Dictionary<(bool NpcWholeImage, int BlockId, int WeaponBlockId, int Sequence, int Frame), (Texture2D Texture, Vector2 Offset)> _cache = new();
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
        _statuses = new BattleStatusView(unit, fx);
        AddChild(_statuses);
        var name = new Label
        {
            Name = "UnitName",
            Text = unit.Name,
            Position = new Vector2(-48, -88),
            Size = new Vector2(96, 18),
            VerticalAlignment = VerticalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        name.AddThemeFontSizeOverride("font_size", 14);
        name.AddThemeColorOverride("font_color", new Color("ffff80"));
        name.AddThemeColorOverride("font_shadow_color", Colors.Black);
        name.AddThemeConstantOverride("shadow_offset_x", 1);
        name.AddThemeConstantOverride("shadow_offset_y", 1);
        AddChild(name);
        _hp = new ProgressBar
        {
            Name = "Health",
            ShowPercentage = false,
            Position = new Vector2(-20, -93),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            MinValue = 0,
            MaxValue = Math.Max(1, unit.MaxHp),
            Value = unit.Hp,
        };
        var track = new StyleBoxFlat { BgColor = new Color("262024"), BorderColor = new Color("311611"), AntiAliasing = false };
        track.SetBorderWidthAll(1);
        _hp.AddThemeStyleboxOverride("background", track);
        _hp.AddThemeStyleboxOverride("fill", new StyleBoxFlat
        {
            BgColor = new Color("df1718"),
            BorderColor = new Color("ff9990"),
            BorderWidthTop = 1,
            AntiAliasing = false,
            ExpandMarginLeft = -1,
            ExpandMarginRight = -1,
            ExpandMarginTop = -1,
            ExpandMarginBottom = -1,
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

    /// <summary>
    /// 返回指定战斗姿态的播放时长（秒）。NPC 整图按请求槽计数，缺槽时与绘制相同回退到阵营待机；
    /// 整图不可用时再按 <c>BodyBlockId</c> 分层计数。技能时间轴用此时长对齐出手。
    /// </summary>
    internal double PoseDuration(BattlePose pose)
    {
        var sequence = (int)pose + _unit.Team;
        if (TryCountNpcFrames(sequence, out _, out var npcCount))
            return npcCount / Fps;
        return NtsJma.TryGetSeqFrameCount(_root, _layers.BodyBlockId, sequence, _layers.WeaponBlockId, out var count)
            ? count / Fps : 0;
    }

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
            : _unit.Defending || _unit.CannotAct ? (int)BattlePose.Held : (int)BattlePose.Idle;
        var sequence = _duration > 0 && _unit.IsAlive ? _walk : pose + _unit.Team;
        // 32/33 只有定身姿势。循环八方向站立槽表现转身，只抬高人物，不移动脚下阵位和头顶 UI。
        var spinning = _statuses.InWhirlwind;
        if (spinning)
        {
            var facing = (int)(clock * Fps) % JmaFacing.OffsetVectors.Length;
            sequence = JmaFacing.StandSeqForWalkSeq(facing);
        }
        else if (_unit.IsAlive && Knockdown is { } fall)
        {
            pose = (int)BattlePose.Down;
            sequence = pose + (fall.FaceRight ? 1 : 0);
        }
        _sprite.Offset = spinning ? Vector2.Up * 12 : Vector2.Zero;
        if (_requestedSequence != sequence) SetSequence(sequence);
        if (!spinning && _unit.IsAlive && Knockdown is { } knockdown) _elapsed = knockdown.Seconds;
        // 缺槽回退后 _sequence 已是队伍待机 16+Team，循环按实际槽判断，避免请求姿势不是待机时播一次就停。
        var loopIdle = pose == 16 || (_usingNpcWholeImage && _sequence == 16 + _unit.Team);
        var next = _duration > 0 ? (int)(_travel * Fps) % _frames
            : loopIdle ? (int)(clock * Fps) % _frames : Math.Min((int)(_elapsed * Fps), _frames - 1);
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
        SyncClones();
        QueueRedraw();
    }

    /// <summary>在姿态、朝向和隐身透明度更新后，同步左右两道分身。</summary>
    private void SyncClones()
    {
        var active = Alive && _unit.Statuses.ContainsKey(BattleStatus.Clone);
        if (active && _clones.Count == 0)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var clone = new Sprite2D
                {
                    Centered = false,
                    Position = new Vector2(22, -11) * side,
                    TextureFilter = _sprite.TextureFilter,
                    ShowBehindParent = true
                };
                _sprite.AddChild(clone);
                _clones.Add(clone);
            }
        }
        foreach (var clone in _clones)
        {
            clone.Visible = active;
            clone.Texture = active ? _sprite.Texture : null;
            clone.Offset = _sprite.Offset;
            clone.SelfModulate = new Color(1, 1, 1, 0.58f);
        }
    }

    /// <summary>
    /// 切换播放槽。NPC 整图先解析实际槽并记下帧数；解析失败则回退身体分层。
    /// 副作用：重置帧时钟，并把 <c>_sequence</c> 设为实际播放槽。
    /// </summary>
    private void SetSequence(int sequence)
    {
        _requestedSequence = sequence;
        _elapsed = 0;
        _frame = -1;
        if (TryCountNpcFrames(sequence, out var resolved, out var npcCount))
        {
            _usingNpcWholeImage = true;
            _sequence = resolved;
            _frames = npcCount;
            return;
        }

        _usingNpcWholeImage = false;
        if (!NtsJma.TryGetSeqFrameCount(_root, _layers.BodyBlockId, sequence, _layers.WeaponBlockId, out _frames) || _frames < 1) _frames = 1;
        _sequence = sequence;
    }

    /// <summary>
    /// 按当前实际槽读取一帧并贴到精灵。节点原点是脚底：<c>DrawOffset</c> 相对 JMA 实体原点，
    /// 须再下移 <c>FootY=29</c> 才与分层合成同一套站位。单帧解码失败时保留上一帧，不隐藏角色。
    /// 禁止把 <c>NpcBlockId</c> 送进分层合成。
    /// </summary>
    private void ApplyFrame()
    {
        var blockId = _usingNpcWholeImage ? _layers.NpcBlockId : _layers.BodyBlockId;
        var weaponBlockId = _usingNpcWholeImage ? 0 : _layers.WeaponBlockId;
        var cacheKey = (_usingNpcWholeImage, blockId, weaponBlockId, _sequence, _frame);
        if (!_cache.TryGetValue(cacheKey, out var frame))
        {
            if (_usingNpcWholeImage)
            {
                if (!NtsJma.TryReadNpcFrame(_root, _layers.NpcBlockId, _sequence, _frame, out var npcFrame))
                    return;
                using var npcImage = Image.CreateFromData(npcFrame.Raster.Width, npcFrame.Raster.Height, false, Image.Format.Rgba8, npcFrame.Raster.Rgba);
                // DrawOffset 贴的是实体原点；战斗节点在脚底，与 002 一样把原点抬到 FootY。
                frame = (ImageTexture.CreateFromImage(npcImage), new Vector2(npcFrame.OffsetX, FootY + npcFrame.OffsetY));
            }
            else
            {
                if (!NtsJma.TrySynthesizeFrame(_root, _layers.BodyBlockId, _sequence, _frame, _layers.WeaponBlockId,
                        out var raster, out var ox, out var oy)) return;
                using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
                frame = (ImageTexture.CreateFromImage(image), new Vector2(-ox, FootY - oy));
            }
            _cache[cacheKey] = frame;
        }
        _sprite.Texture = frame.Texture;
        _sprite.Position = frame.Offset;
    }

    /// <summary>
    /// 解析 NPC 战斗槽并读取帧数。前置条件：调用方仅在需要整图计数时使用。
    /// 解析或计数失败时返回 false，由调用方回退分层；不得把整图块送进分层 API。
    /// </summary>
    private bool TryCountNpcFrames(int requestedSequence, out int resolved, out int frameCount)
    {
        resolved = requestedSequence;
        frameCount = 0;
        return _layers.NpcBlockId > 0
            && NpcJmaPlayback.ResolveBattleSequence(_root, _layers.NpcBlockId, requestedSequence, _unit.Team, out resolved)
            && NtsJma.TryGetNpcSeqFrameCount(_root, _layers.NpcBlockId, resolved, out frameCount)
            && frameCount > 0;
    }

}
