using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>WorldMap.tscn 的入口。将地图会话投影到场景，处理移动、镜头和遇敌。</summary>
public partial class WorldMapController : Node2D
{
    private const int HitboxPixels = NtsMap.CellPixels;

    public string AssetsRoot { get; set; } = "";
    public ResolvedContent? ResolvedContent { get; set; }
    public WorldSession? RestoredSession { get; set; }
    public IEquipCatalog? EquipCatalog { get; set; }
    public PlayerInventory? PlayerInventory { get; set; }
    internal string Notice { get; set; } = "";
    internal Func<(bool, string)>? SaveProgress { get; set; }
    internal Action? Leave { get; set; }
    internal Func<int, NpcCharacter>? Officer { get; set; }
    internal Action<int>? Duel { get; set; }
    internal QuestInteraction? Quests { get; set; }
    private QuestMarkers? _markers;
    // 只有主动点击的目标可以在抵达后打开窗口；路口则按脚底入区自动触发。
    private (MapPoint Point, Action Open)? _pending;
    private RoadGate? _insideGate;
    // 只有在本图空地按下的鼠标才允许连续寻路，换场和关窗不继承按住状态。
    private MouseButton _walkingButton;

    // 地图的业务状态，生命周期可以跨越多次场景重建。
    private WorldSession? _session;

    /// <summary>在地图节点销毁前将队伍和位置交给 GameMain。</summary>
    public WorldSession? ExportSession() => _session;

    /// <summary>选择最靠近玩家的地图拼块，作为战场外围背景。</summary>
    public Texture2D? EncounterBackdrop() => GetNode<Node2D>("MapTiles").GetChildren()
        .OfType<Sprite2D>().Where(tile => tile.Texture is not null)
        .MinBy(tile => (tile.Position + tile.GetRect().GetCenter()).DistanceSquaredTo(_playerRoot!.Position))?.Texture;

    private Node2D? _sortedRoot;
    private Node2D? _playerRoot;
    private Sprite2D? _playerSprite;
    private Camera2D? _camera;
    private readonly List<Area2D> _enemyAreas = new();
    private readonly List<Node2D> _enemyRoots = new();
    /// <summary>与 <see cref="WorldSession.MapNpcs"/> 按下标对齐的敌人视图，每帧 Tick 站立循环。</summary>
    private readonly List<ActorView> _enemyViews = new();
    // 防止延迟转场前重复过境或请求战斗。
    private bool _leavingMap;

    private ActorView? _playerView;
    private readonly PlayerPathDriver _pathDriver = new();
    private WorldHudController? _hud;

    // 绑定地图节点和镜头，创建或接回会话后装配 HUD。
    public override void _Ready()
    {
        _sortedRoot = GetNode<Node2D>("Sorted");
        _playerRoot = GetNode<Node2D>("Sorted/Player");
        _playerSprite = GetNode<Sprite2D>("Sorted/Player/Sprite");
        _camera = GetNode<Camera2D>("Camera2D");
        _camera.MakeCurrent();
        _playerView = new ActorView(_playerRoot, _playerSprite);
        _playerView.BindAssetsRoot(AssetsRoot);

        if (ResolvedContent is null || string.IsNullOrEmpty(AssetsRoot))
        {
            GD.PrintErr("WorldMap: missing ResolvedContent or AssetsRoot.");
            return;
        }

        try
        {
            BuildWorld(ResolvedContent);
            SetupWorldHud();
        }
        catch (Exception ex)
        {
            GD.PrintErr($"WorldMap: build failed: {ex}");
        }
    }

    private void SetupWorldHud()
    {
        _hud = new WorldHudController
        {
            Player = _session?.Player,
            Inventory = PlayerInventory,
            Catalog = EquipCatalog ?? new StubEquipCatalog(),
            AssetsRoot = AssetsRoot,
            OnEquipChanged = () => _playerView?.RefreshAfterEquip(_session!.Player),
            Quests = Quests,
            Notice = Notice,
            SaveProgress = SaveProgress,
            Leave = Leave,
            Officer = Officer,
            Duel = Duel,
            Challenge = () =>
            {
                _leavingMap = true;
                _session!.MarkEncounterConsumed();
                GetParent<GameMain>().EnterBattle();
            },
        };
        AddChild(_hud);
        if (Quests != null)
        {
            _insideGate = Quests.GateAt(Quests.Foot);
            _hud.CancelWalk += CancelWalk;
            _markers = new(_sortedRoot!, AssetsRoot, Quests, _hud.QuestPanel!, Approach);
            _hud.QuestPanel!.BeginOpening();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_session is null || _leavingMap)
            return;

        if (@event is InputEventMouseButton { Pressed: true } mb
            && (mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right))
        {
            if (!ShouldBlockMapPathing())
            {
                MoveTo(GetCanvasTransform().AffineInverse() * mb.Position);
                _walkingButton = mb.ButtonIndex;
                GetViewport().SetInputAsHandled();
            }
        }
    }

    // 推进地图移动和人物显示，检测是否应切入战斗。
    public override void _Process(double delta)
    {
        if (_session is null || _playerView is null || _leavingMap)
            return;

        if (_hud?.SuppressesMapPathing == true)
        {
            CancelWalk();
            return;
        }
        if (_walkingButton != MouseButton.None)
        {
            if (!Input.IsMouseButtonPressed(_walkingButton)) _walkingButton = MouseButton.None;
            else if (!ShouldBlockMapPathing()) MoveTo(GetGlobalMousePosition());
        }

        var moved = _pathDriver.TickMove(delta, _session);
        if (Quests != null && moved)
        {
            var foot = Quests.Foot;
            _hud!.QuestPanel!.UpdateDirection(foot);
            var entered = Quests.GateAt(foot);
            var cross = entered != null && entered != _insideGate;
            _insideGate = entered;
            if (cross)
            {
                CancelWalk();
                try
                {
                    Quests.Travel();
                    _leavingMap = true;
                }
                catch (Exception ex)
                {
                    GD.PrintErr($"Travel: {ex}");
                    _hud.QuestPanel.TravelFailed();
                }
                return;
            }
            if (_pending is { } pending && pending.Point.InReach(foot))
            {
                CancelWalk();
                pending.Open();
            }
        }
        else if (!moved) _pending = null;
        _playerView.Tick(delta, _session.Player);
        _markers?.Tick(delta);
        for (var i = 0; i < _enemyViews.Count && i < _session.MapNpcs.Count; i++)
            _enemyViews[i].Tick(delta, _session.MapNpcs[i]);
        _playerView.SyncCamera(_camera!, _session.Player);

        if (_hud?.SuppressesMapPathing == true || !_session.TryEncounter())
            return;

        _leavingMap = true;
        _pathDriver.ClearPath();
        _session.MarkEncounterConsumed();
        GetParent<GameMain>()?.EnterBattle();
    }

    /// <summary>窗口接管输入时，阻止同一次点击触发地图移动。</summary>
    private bool ShouldBlockMapPathing()
    {
        if (GetViewport().GuiGetHoveredControl() is not null)
            return true;
        return _hud is not null && _hud.SuppressesMapPathing;
    }

    private void MoveTo(Vector2 world)
    {
        if (_pending != null) CancelWalk();
        _pathDriver.TrySetTargetFromWorldPosition(_session!, world);
    }

    private void CancelWalk()
    {
        _pending = null;
        _walkingButton = MouseButton.None;
        _pathDriver.ClearPath();
        _session!.Player.Behavior = BehaviorState.Idle;
    }

    /// <summary>先取消旧目标，再决定就地对话或寻路。路标只设终点，不直接发起换场。</summary>
    private void Approach(MapPoint point, Action? open)
    {
        if (_leavingMap || _hud!.SuppressesMapPathing) return;
        CancelWalk();
        if (open != null && point.InReach(Quests!.Foot))
        {
            open();
            return;
        }
        if (_pathDriver.TrySetTargetFromPixel(_session!, point.X, point.Y) && open != null)
            _pending = (point, open);
    }

    /// <summary>按区域创建或恢复业务会话，再建立地面、场景物件和角色。</summary>
    private void BuildWorld(ResolvedContent content)
    {
        var factory = new WorldSessionFactory(
            areaId => NtsMap.LoadFromGround(AssetsRoot, areaId),
            scene => new CharacterRoster(scene, EquipCatalog ?? new StubEquipCatalog(), NpcTable.Load(AssetsRoot)));
        _session = factory.Open(content, RestoredSession);
        RestoredSession = null;
        var map = _session.Map;
        GD.Print($"WorldMap: AreaId={content.AreaId} size={map.ImgW}x{map.ImgH} objects={map.Objects.Count} spawn=({_session.PlayerX},{_session.PlayerY}) enemies={_session.MapNpcs.Count}");
        var mapRoot = GetNode<Node2D>("MapTiles");
        foreach (var child in mapRoot.GetChildren())
            child.QueueFree();

        LoadMapTiles(map, mapRoot);
        ClearSortedActors(keepPlayer: true);
        LoadMapObjects(map);
        ConfigureCamera(map);

        _pathDriver.ClearPath();
        _playerView!.Prime(_session.Player);
        _playerView.SyncCamera(_camera!, _session.Player);
        _camera!.ResetSmoothing();
        _camera.ForceUpdateScroll();
        SpawnEnemies();
    }

    private void ConfigureCamera(NtsMap map)
    {
        _camera!.Zoom = Vector2.One;
        _camera.LimitEnabled = true;
        _camera.LimitLeft = 0;
        _camera.LimitTop = 0;
        _camera.LimitRight = Math.Max(map.ImgW, 1);
        _camera.LimitBottom = Math.Max(map.ImgH, 1);
        _camera.PositionSmoothingEnabled = true;
        _camera.PositionSmoothingSpeed = 10f;
    }

    /// <summary>按拼块坐标放置地图纹理，图像字节由归档读取器提供。</summary>
    private void LoadMapTiles(NtsMap map, Node2D parent)
    {
        var tiles = new MapTileArchive(AssetsRoot);
        foreach (var tile in map.Tiles)
        {
            if (!tiles.TryReadJpeg(tile.Scene, out var jpeg))
            {
                GD.Print($"WorldMap: missing map jpeg scene={tile.Scene}");
                continue;
            }

            Godot.Image image = new();
            if (image.LoadJpgFromBuffer(jpeg) != Error.Ok)
            {
                GD.Print($"WorldMap: jpeg decode failed scene={tile.Scene}");
                continue;
            }

            var sprite = new Sprite2D
            {
                Texture = ImageTexture.CreateFromImage(image),
                Position = new Vector2(tile.X, tile.Y),
                Centered = false,
            };
            parent.AddChild(sprite);
        }
    }

    private void ClearSortedActors(bool keepPlayer)
    {
        if (_sortedRoot is null)
            return;

        foreach (var child in _sortedRoot.GetChildren())
        {
            if (keepPlayer && ReferenceEquals(child, _playerRoot))
                continue;
            child.QueueFree();
        }

        _enemyAreas.Clear();
        _enemyRoots.Clear();
        _enemyViews.Clear();
    }

    private void LoadMapObjects(NtsMap map)
    {
        if (_sortedRoot is null)
            return;

        var gfx = new NtsMapObjectGfx(AssetsRoot);
        var loaded = 0;
        for (var i = 0; i < map.Objects.Count; i++)
        {
            var obj = map.Objects[i];
            if (!gfx.TryLoad(obj.Id, out var raster))
                continue;

            var root = new Node2D
            {
                Name = $"Obj_{obj.Id}_{i}",
                Position = new Vector2(obj.X, obj.Y + raster.Height),
            };
            var sprite = new Sprite2D
            {
                Centered = false,
                Position = new Vector2(0, -raster.Height),
                Texture = EnemyRasterToTexture(raster),
            };
            root.AddChild(sprite);
            _sortedRoot.AddChild(root);
            loaded++;
        }

        if (_playerRoot is not null && _playerRoot.GetParent() == _sortedRoot)
            _sortedRoot.MoveChild(_playerRoot, _sortedRoot.GetChildCount() - 1);

        GD.Print($"WorldMap: loaded {loaded}/{map.Objects.Count} map objects");
    }

    /// <summary>按地图 NPC 脚底坐标创建敌人节点、ActorView 和点击盒。优先整图/分层动画，贴图失败时才用静帧或占位。</summary>
    private void SpawnEnemies()
    {
        foreach (var old in _enemyRoots)
            old.QueueFree();
        _enemyRoots.Clear();
        _enemyAreas.Clear();
        _enemyViews.Clear();

        if (_sortedRoot is null || _session is null)
            return;

        var npcs = _session.MapNpcs;
        for (var i = 0; i < npcs.Count; i++)
        {
            var npc = npcs[i];
            var enemyRoot = new Node2D
            {
                Name = $"Enemy_{i}",
                Position = new Vector2(npc.FootX, npc.FootY),
            };
            var sprite = new Sprite2D { Centered = false };
            enemyRoot.AddChild(sprite);

            var view = new ActorView(enemyRoot, sprite);
            view.BindAssetsRoot(AssetsRoot);
            view.Prime(npc);

            if (sprite.Texture is null)
            {
                int sw = HitboxPixels, sh = HitboxPixels;
                if (TryLoadEnemyStandSprite(_session.Content, i, out var tex, out var w, out var h))
                {
                    sprite.Texture = tex;
                    sw = w;
                    sh = h;
                }
                else
                    sprite.Texture = PlaceholderTexture(Colors.IndianRed);

                sprite.Position = new Vector2(-sw * 0.5f, -sh);
            }

            var area = new Area2D();
            var shape = new CollisionShape2D
            {
                Shape = new RectangleShape2D { Size = new Vector2(HitboxPixels, HitboxPixels) },
                Position = new Vector2(0, -HitboxPixels * 0.5f),
            };
            area.AddChild(shape);
            enemyRoot.AddChild(area);
            _sortedRoot.AddChild(enemyRoot);
            _enemyRoots.Add(enemyRoot);
            _enemyAreas.Add(area);
            _enemyViews.Add(view);
        }
    }

    /// <summary>ActorView 取帧失败时的静帧回退。仍按 <c>NpcIdToBlockId</c> 合成玩家身体块，不把整图块送进分层 API。</summary>
    private bool TryLoadEnemyStandSprite(
        ResolvedContent content,
        int enemyIndex,
        out ImageTexture texture,
        out int width,
        out int height)
    {
        texture = null!;
        width = height = 0;

        if (enemyIndex >= content.EnemyNpcIds.Count)
            return false;

        var npcId = content.EnemyNpcIds[enemyIndex];
        if (!content.NpcIdToBlockId.TryGetValue(npcId, out var blockId))
            return false;

        if (!NtsJma.TrySynthesizeFrame(AssetsRoot, blockId, seq: 0, frameIndex: 0, out var raster))
            return false;

        texture = EnemyRasterToTexture(raster);
        width = raster.Width;
        height = raster.Height;
        return true;
    }

    private static ImageTexture EnemyRasterToTexture(NtsRaster raster)
    {
        var image = Godot.Image.CreateFromData(
            raster.Width,
            raster.Height,
            false,
            Godot.Image.Format.Rgba8,
            raster.Rgba);
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture PlaceholderTexture(Color color)
    {
        var image = Godot.Image.CreateEmpty(HitboxPixels, HitboxPixels, false, Godot.Image.Format.Rgba8);
        image.Fill(color);
        return ImageTexture.CreateFromImage(image);
    }
}
