using System;
using System.Linq;
using Godot;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>主场景的生命周期。启动时先解析资源，再开放登录、地图和战斗。</summary>
public enum SliceGameState
{
    Boot,
    Resolving,
    Login,
    WorldRoam,
    Battle,
}

/// <summary>Main.tscn 的根节点。负责组装依赖、切换场景，并在战斗期间保管地图会话。</summary>
public partial class GameMain : Node2D
{
    private const string LoginScenePath = "res://scenes/ui/Login.tscn";
    private const string WorldScenePath = "res://scenes/world/WorldMap.tscn";
    private const string BattleScenePath = "res://scenes/combat/Battle.tscn";

    // 当前场景的唯一挂载点；界面场景外层还有一层 CanvasLayer。
    private Node? _stateRoot;
    private SliceGameState _state = SliceGameState.Boot;

    public string AssetsRoot { get; private set; } = "";
    /// <summary>本次启动已选定的地图和角色资源，供首次进图时构建会话。</summary>
    public ResolvedContent? ResolvedContent { get; private set; }
    public IEquipCatalog EquipCatalog { get; private set; } = new StubEquipCatalog();
    public PlayerInventory PlayerInventory { get; private set; } = new();

    // 切入战斗时暂存，返回地图后交还给新场景，保留队伍、位置和遇敌状态。
    private WorldSession? _stashedWorldSession;
    // 进入战斗前截取的地图拼块纹理，区别于战斗地面。
    private Texture2D? _battleBackdrop;

    public override void _Ready() => ChangeState(SliceGameState.Boot);

    /// <summary>先取得地图会话，再延迟换场，避免在触发遇敌的回调里释放地图节点。</summary>
    public void EnterBattle()
    {
        if (FindStateNode<WorldMapController>() is not { } worldMap) return;
        _stashedWorldSession = worldMap.ExportSession();
        _battleBackdrop = worldMap.EncounterBackdrop();
        Callable.From(() => ChangeState(SliceGameState.Battle)).CallDeferred();
    }

    /// <summary>战斗已完成回写，重新创建地图视图并接回原会话。</summary>
    public void ReturnToWorld(bool won)
    {
        GD.Print($"GameMain: battle ended won={won}");
        ChangeState(SliceGameState.WorldRoam);
    }

    /// <summary>释放旧场景，按新状态执行启动流程或挂载对应场景。</summary>
    public void ChangeState(SliceGameState next)
    {
        _state = next;
        ClearStateRoot();

        switch (next)
        {
            case SliceGameState.Boot:
                RunBoot();
                break;
            case SliceGameState.Resolving:
                RunResolving();
                break;
            case SliceGameState.Login:
                MountLogin();
                break;
            case SliceGameState.WorldRoam:
                MountWorld();
                break;
            case SliceGameState.Battle:
                MountBattle();
                break;
        }
    }

    /// <summary>检查资源入口，缺少关键数据时停在错误提示。</summary>
    private void RunBoot()
    {
        AssetsRoot = NtsPaths.ResolveAssetsRoot();
        if (!TryValidateBootAssets(AssetsRoot, out var message))
        {
            ShowFullscreenMessage(message);
            return;
        }

        ChangeState(SliceGameState.Resolving);
    }

    /// <summary>选择可用地图与角色，初始化装备目录和玩家背包。</summary>
    private void RunResolving()
    {
        ShowFullscreenMessage("正在解析资源…");

        try
        {
            ResolvedContent = OS.GetCmdlineUserArgs().Contains("--full-battle")
                ? ContentResolver.Resolve(AssetsRoot, BattleFormation.Capacity, BattleFormation.Capacity)
                : ContentResolver.Resolve(AssetsRoot);
            PrintResolvedContent(ResolvedContent);
        }
        catch (Exception ex)
        {
            ShowFullscreenMessage($"资源解析失败：{ex.Message}");
            return;
        }

        try
        {
            var items = ItemTable.Load(AssetsRoot);
            var weapBody = WeapBodyTable.Load(AssetsRoot);
            EquipCatalog = new ItemEquipCatalog(items, weapBody);
            PlayerInventory = StarterInventory.Create(EquipCatalog);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"Item.Dat load failed, using StubEquipCatalog: {ex.Message}");
            EquipCatalog = new StubEquipCatalog();
            PlayerInventory = new PlayerInventory();
        }

        ChangeState(SliceGameState.Login);
    }

    /// <summary>连接进入游戏信号，等按钮回调返回后再切换场景。</summary>
    private void MountLogin()
    {
        var packed = GD.Load<PackedScene>(LoginScenePath);
        var login = packed.Instantiate<LoginController>();
        login.AssetsRoot = AssetsRoot;
        login.EnterGame += () => Callable.From(() => ChangeState(SliceGameState.WorldRoam)).CallDeferred();
        AttachStateRoot(login);
    }

    /// <summary>向地图注入共享资源；首次进入时没有待恢复会话。</summary>
    private void MountWorld()
    {
        if (ResolvedContent is null)
        {
            ShowFullscreenMessage("资源尚未解析，无法进入地图。");
            return;
        }

        var packed = GD.Load<PackedScene>(WorldScenePath);
        var world = packed.Instantiate<WorldMapController>();
        world.AssetsRoot = AssetsRoot;
        world.ResolvedContent = ResolvedContent;
        world.EquipCatalog = EquipCatalog;
        world.PlayerInventory = PlayerInventory;
        world.RestoredSession = _stashedWorldSession;
        _stashedWorldSession = null;
        AttachStateRoot(world);
    }

    /// <summary>将原队伍交给战斗控制器，并在完成信号后安排回图。</summary>
    private void MountBattle()
    {
        if (ResolvedContent is null)
        {
            ShowFullscreenMessage("资源尚未解析，无法进入战斗。");
            return;
        }

        var packed = GD.Load<PackedScene>(BattleScenePath);
        var battle = packed.Instantiate<BattleController>();
        battle.AssetsRoot = AssetsRoot;
        battle.Backdrop = _battleBackdrop;
        _battleBackdrop = null;
        battle.Completed += won => Callable.From(() => ReturnToWorld(won)).CallDeferred();
        battle.Session = _stashedWorldSession;
        AttachStateRoot(battle);
    }

    private void ShowFullscreenMessage(string text)
    {
        var layer = new CanvasLayer();
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(label);
        AttachStateRoot(layer);
    }

    private static bool TryValidateBootAssets(string assetsRoot, out string message)
    {
        var dataDir = NtsPaths.DataDirectory(assetsRoot);
        var itemDat = System.IO.Path.Combine(dataDir, "Item.Dat");
        var groundMmg = System.IO.Path.Combine(dataDir, "Ground.MMG");

        if (!System.IO.File.Exists(itemDat) || !System.IO.File.Exists(groundMmg))
        {
            message = "缺少必要数据文件：assets/data/Item.Dat 或 Ground.MMG。";
            return false;
        }

        message = "";
        return true;
    }

    private void PrintResolvedContent(ResolvedContent content)
    {
        var allies = string.Join(",", content.AllyNpcIds);
        var enemies = string.Join(",", content.EnemyNpcIds);
        var blocks = string.Join(
            ",",
            content.NpcIdToBlockId.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}->{kv.Value:D4}"));
        var npcBlocks = string.Join(
            ",",
            content.NpcIdToNpcBlockId.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}->{kv.Value:D4}"));

        GD.Print(
            $"ContentResolver: Scene={content.SceneName} AreaId={content.AreaId} allies=[{allies}] enemies=[{enemies}] blocks=[{blocks}] npcBlocks=[{npcBlocks}]");

        if (ContentResolver.LastResolveWarning is { } warning)
            GD.Print(warning);
    }

    private T? FindStateNode<T>() where T : class
    {
        if (_stateRoot is T direct)
            return direct;
        if (_stateRoot is null)
            return null;
        foreach (var child in _stateRoot.GetChildren())
        {
            if (child is T match)
                return match;
        }

        return null;
    }

    /// <summary>地图直接挂在根节点，界面通过 CanvasLayer 获得视口布局。</summary>
    private void AttachStateRoot(Node node)
    {
        if (node is Control control)
        {
            control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var layer = new CanvasLayer { Name = "StateUiLayer" };
            layer.AddChild(control);
            _stateRoot = layer;
            AddChild(layer);
            return;
        }

        _stateRoot = node;
        AddChild(node);
    }

    /// <summary>同步移除旧场景，防止旧界面在切换后的首帧仍遮住地图。</summary>
    private void ClearStateRoot()
    {
        if (_stateRoot is null)
            return;

        RemoveChild(_stateRoot);
        _stateRoot.Free();
        _stateRoot = null;
    }
}
