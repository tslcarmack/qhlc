using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.World.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Game;

/// <summary>Battle.tscn 的入口。衔接选招、动作播放、命中结算和战后回图。</summary>
public partial class BattleController : Control
{
    internal Party? Company { get; set; }
    internal NpcCharacter? Rival { get; set; }
    private readonly Random _random = new();
    private BattleEncounter _encounter = null!;
    private BattleCommandMenu _menu = null!;
    // 战斗 UID 到显示节点的映射。不同阵位可以使用同一个 NPC 模型。
    private readonly Dictionary<int, BattleActorView> _actors = new();
    private Battle? _battle;
    // 全场累计秒数，用于同步人物动画。
    private double _clock;
    // 进入下一动作阶段前的剩余秒数。
    private double _delay;
    private BattleProfiles _profiles = null!;
    private readonly bool _allSkills = OS.GetCmdlineUserArgs().Contains("--all-skills");
    private IActionMotion? _motion;
    private readonly HitPresenter _hits = new(new HealthFeedback(), new BodyFeedback(), new FloatingText());
    private enum Stage { Ready, Approach, Playing, Impact, Recovery, Return }
    private Stage _stage;
    private BattleUnit? _pendingActor;
    // 已提交但尚未归位的指令，命中前不改变目标属性。
    private BattleAction? _pendingAction;
    // 玩家选招期间暂停回合推进，人物动画继续更新。
    private bool _waiting;
    private bool _auto;
    // 等待结算提示结束和回图，禁止开启下一回合。
    private bool _ending;

    private Node2D _field = null!;
    private BattleFxPlayer? _fx;
    private Label _round = null!;
    private Label _turn = null!;
    private Label _hint = null!;
    private Label _outcome = null!;
    private RichTextLabel _log = null!;
    private Godot.Timer _finishTimer = null!;

    [Signal]
    public delegate void CompletedEventHandler(bool won);

    public string AssetsRoot { get; set; } = "";
    public WorldSession? Session { get; set; }
    internal PlayerInventory? Bag { get; set; }
    public Texture2D? Backdrop { get; set; }

    // 装配战斗规则、菜单、角色和音乐；初始化失败时安排返回地图。
    public override void _Ready()
    {
        _field = GetNode<Node2D>("Battlefield");
        _round = GetNode<Label>("Hud/TopBar/Top/Round");
        _turn = GetNode<Label>("Hud/CommandPanel/CommandLayout/Summary/Turn");
        _hint = GetNode<Label>("Hud/CommandPanel/CommandLayout/Summary/Hint");
        _outcome = GetNode<Label>("Hud/TopBar/Top/Outcome");
        _log = GetNode<RichTextLabel>("Hud/LogPanel/Log");
        var commands = GetNode<HBoxContainer>("Hud/CommandPanel/CommandLayout/Commands");
        _finishTimer = GetNode<Godot.Timer>("FinishTimer");
        _finishTimer.Timeout += () => EmitSignal(SignalName.Completed, _finishTimer.GetMeta("won").AsBool());
        GetNode<TextureRect>("Backdrop").Texture = Backdrop;
        _round.AddThemeColorOverride("font_color", new Color("ffdf89"));
        _turn.AddThemeColorOverride("font_color", new Color("ffdf89"));
        _hint.AddThemeFontSizeOverride("font_size", 14);

        if (Session is null || string.IsNullOrWhiteSpace(AssetsRoot))
        {
            _hint.Text = "戰鬥資源未載入";
            ScheduleFinish(false);
            return;
        }

        try
        {
            var skillRows = NtsTemplates.For(AssetsRoot).Skills;
            _profiles = BattleProfiles.Load();
            LoadBattlefield(Session.Map.Group);
            var campaign = Session.Player.Growth != null;
            var levelOption = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith("--skill-level="));
            var rehearsalLevel = int.TryParse(levelOption?["--skill-level=".Length..], out var level) ? level : 1;
            _encounter = new BattleEncounter(Company ?? Session.Party, Rival == null ? Session.MapNpcs : [Rival], skillRows,
                _profiles.Allies, campaign ? [Array.Empty<int>()] : _profiles.Enemies, _allSkills && !campaign, Bag, Rival?.Id, rehearsalLevel);
            _battle = _encounter.Battle;
            _menu = new BattleCommandMenu(_battle, _actors, commands, _turn, _hint, _allSkills && !campaign,
                Submit, StartAuto, new ItemIcons(AssetsRoot, () => ItemTable.Load(AssetsRoot)));
            BuildActors();
            StartBattleMusic();
            Resized += LayoutActors;
            _outcome.Text = Rival == null ? Session.Content.SceneName : $"单挑 · {Rival.Name}";
            AppendLog($"遭遇戰開始  {_encounter.AllyCount} VS {_encounter.EnemyCount}");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"Battle initialization failed: {ex}");
            _hint.Text = "戰鬥初始化失敗";
            ScheduleFinish(false);
        }
    }

    [Export] public string BattleTrack { get; set; } = "WC0001.wav";

    /// <summary>在战斗场景下创建循环音乐，回图时播放器随场景销毁。</summary>
    private void StartBattleMusic()
    {
        if (string.IsNullOrWhiteSpace(BattleTrack)) return;
        var path = System.IO.Path.Combine(NtsPaths.SoundDirectory(AssetsRoot), BattleTrack);
        var track = System.IO.File.Exists(path) ? AudioStreamWav.LoadFromFile(path) : null;
        if (track == null || track.GetLength() <= 0)
        {
            GD.PushWarning($"Cannot load battle music: {path}");
            return;
        }
        track.LoopBegin = 0;
        track.LoopEnd = (int)Math.Round(track.GetLength() * track.MixRate);
        track.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        var music = GetNode<AudioStreamPlayer>("BattleMusic");
        music.Stream = track;
        music.Play();
    }

    /// <summary>按地图组选择战斗地面，首选资源不可用时依次尝试备用图。</summary>
    private void LoadBattlefield(byte mapGroup)
    {
        const string argument = "--battle-field=";
        var selection = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(argument, StringComparison.Ordinal));
        var preferred = selection != null && byte.TryParse(selection[argument.Length..], out var group) ? group : mapGroup;
        var gfx = new NtsMapObjectGfx(AssetsRoot);
        foreach (var id in new[] { preferred, mapGroup, BattleLayout.DefaultField }.Distinct())
        {
            if (!gfx.TryLoadBattlefield(id, out var raster)) continue;
            using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
            var texture = ImageTexture.CreateFromImage(image);
            texture.ResourceName = $"FField{id}.bmp";
            GetNode<TextureRect>("Ground").Texture = texture;
            if (id != preferred) GD.PushWarning($"Battlefield {preferred} unavailable; using {texture.ResourceName}.");
            return;
        }
        GD.PushWarning($"Battlefield {preferred} and its fallbacks are unavailable in Images archives.");
    }

    // 每帧先更新角色；当前动作完全归位后，才轮到下一单位选招。
    public override void _Process(double delta)
    {
        _clock += delta;
        foreach (var actor in _actors.Values) actor.Tick(_clock, delta);
        if (_ending || _waiting || _battle is null) return;
        _delay -= delta;
        if (_delay > 0) return;
        if (_stage != Stage.Ready)
        {
            AdvanceAction();
            return;
        }

        if (_battle.IsFinished) { FinishBattle(); return; }
        if (_battle.CurrentActor is null)
        {
            _battle.BeginInteractiveRound();
            _round.Text = $"第 {_battle.Round} 回合";
        }
        var current = _battle.CurrentActor!;
        foreach (var (uid, view) in _actors) view.Active = uid == current.Uid;
        if (current.Team == 1 || _auto || current.CannotAct)
            Submit(current, _battle.PlanFor(current));
        else
        {
            _waiting = true;
            _menu.ShowPlayer(current);
        }
    }

    /// <summary>为每个战斗单位创建视图，并共享一个战场特效播放器。</summary>
    private void BuildActors()
    {
        _fx = new BattleFxPlayer(AssetsRoot);
        _field.AddChild(_fx);
        foreach (var unit in _battle!.Units)
        {
            var view = new BattleActorView(AssetsRoot, _encounter.AppearanceFor(unit.Uid), unit, _fx);
            _field.AddChild(view);
            _actors[unit.Uid] = view;
        }
        LayoutActors();
    }

    /// <summary>将战场与地面按同一个整像素原点居中，再计算双方站位。</summary>
    private void LayoutActors()
    {
        var crowded = BattleLayout.Crowded(_encounter.AllyCount, _encounter.EnemyCount);
        // Keep the bitmap and battlefield on the same whole-pixel origin on resize.
        var offset = ((Size - BattleLayout.Canvas) / 2).Floor();
        var ground = GetNode<TextureRect>("Ground");
        ground.Size = BattleLayout.Canvas;
        ground.Position = offset;
        _field.Position = offset + BattleLayout.Origin;
        foreach (var unit in _battle!.Units)
        {
            var count = unit.Team == 0 ? _encounter.AllyCount : _encounter.EnemyCount;
            _actors[unit.Uid].SetHome(BattleLayout.Home(unit, count, crowded));
        }
    }

    private void StartAuto(BattleUnit actor)
    {
        _auto = true;
        Submit(actor, _battle!.PlanFor(actor));
    }

    /// <summary>选药和招降确认都可逐层返回；已提交的动作不能撤回。</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (_waiting && e.IsActionPressed("ui_cancel") && _menu.CancelPrompt())
            GetViewport().SetInputAsHandled();
    }

    /// <summary>确认轮到该单位后收起菜单，选择起手动作与出列位置。</summary>
    private void Submit(BattleUnit actor, BattleAction action)
    {
        if (_battle is null || _battle.CurrentActor?.Uid != actor.Uid) return;
        _waiting = false;
        _menu.Clear();
        if (_auto) _menu.ShowAutoStop(() => _auto = false);
        _turn.Text = actor.Name;
        _hint.Text = $"HP {actor.Hp}/{actor.MaxHp}  SP {actor.Sp}/{actor.MaxSp}";
        _pendingActor = actor;
        _pendingAction = action;
        _stage = Stage.Impact;
        _delay = 0;
        if (actor.CannotAct || action.Kind is BattleActionKind.Defend or BattleActionKind.Flee or BattleActionKind.Medicine
            or BattleActionKind.Capture) return;
        if (action.Targets is not { Count: > 0 } ids || !_actors.TryGetValue(ids[0], out var target)) return;
        _stage = Stage.Approach;
        var id = action.SkillId is int skillId ? _battle.Skills[skillId].For(actor).PresentationId : Battle.MeleeSkillId;
        _motion = _profiles.Motion(id);
        var forward = new Vector2(1, 0.32f).Normalized() * (actor.Team == 0 ? 1 : -1);
        if (_motion.Destination(forward, target.Home) is not { } destination) return;
        _delay = _profiles.AdvanceSeconds;
        _actors[actor.Uid].MoveTo(destination, _delay);
    }

    /// <summary>依次推进出列、播放、命中、收招和归位。技能命中由播放器回调。</summary>
    private void AdvanceAction()
    {
        var actor = _pendingActor!;
        var action = _pendingAction!;
        var view = _actors[actor.Uid];
        switch (_stage)
        {
            case Stage.Approach:
                _stage = Stage.Impact;
                _delay = _profiles.StrikeSeconds;
                var pose = _motion!.Pose;
                if (action.SkillId is int id && _battle!.Skills.TryGetValue(id, out var skill))
                {
                    var targets = _battle.PreviewSkillTargets(action).ToArray();
                    var views = targets.Select(u => _actors[u.Uid]).ToArray();
                    var positions = views.Select(v => v.Position).ToArray();
                    var row = targets.Length == 0 ? 0 : BattleFormation.Cell(targets[0].Slot).Row;
                    _stage = Stage.Playing;
                    _delay = 0;
                    var castTime = _fx!.Play(skill.For(actor), view.Position, positions, actor.Team, pose == BattlePose.Strike,
                        _profiles.StrikeSeconds, OnSkillImpact, view.Home, row, views, view);
                    view.PlayAction(pose, castTime);
                    break;
                }
                view.PlayAction(pose, _delay);
                break;
            case Stage.Playing:
                break;
            case Stage.Impact:
                OnSkillImpact();
                break;
            case Stage.Recovery:
                if (_fx!.IsPlaying()) return;
                _stage = Stage.Return;
                _delay = view.Position == view.Home ? 0 : _profiles.ReturnSeconds;
                if (_delay > 0) view.MoveTo(view.Home, _delay);
                break;
            case Stage.Return:
                _pendingAction = null;
                _pendingActor = null;
                _stage = Stage.Ready;
                break;
        }
    }

    /// <summary>普通攻击计时和技能回调共用此入口。先进入收招阶段，防止重复扣血。</summary>
    private void OnSkillImpact()
    {
        if (_stage is not (Stage.Impact or Stage.Playing)) return;
        _stage = Stage.Recovery;
        _delay = ResolvePendingAction() + _profiles.RecoverySeconds;
    }

    /// <summary>执行一次规则结算，将命中列表交给反馈组件，返回最后一条反馈的延迟秒数。</summary>
    private double ResolvePendingAction()
    {
        if (_battle is null || _pendingAction is null || _pendingActor is null) return 0;
        var step = _battle.ExecuteAction(_pendingAction, _random);
        _fx!.PresentResults(step.Hits, _actors);
        AppendLog(step.Message);
        _hint.Text = $"HP {_pendingActor.Hp}/{_pendingActor.MaxHp}  SP {_pendingActor.Sp}/{_pendingActor.MaxSp}";
        return _hits.Present(step, _actors);
    }

    /// <summary>回写队伍数值并锁定本次遇敌，显示战果后返回地图。</summary>
    private void FinishBattle()
    {
        if (_battle is null || _ending) return;
        _ending = true;
        var result = _encounter.Complete();
        var won = result.WinnerTeam == 0;
        _outcome.Text = result.EndReason == "fled" ? "成功撤離" : won ? "勝利" : result.WinnerTeam == 1 ? "敗北" : "平局";
        _turn.Text = $"戰鬥結束 · {result.Rounds} 回合";
        _hint.Text = "返回地圖";
        if (won && Session!.Player.Growth is { } growth)
        {
            var reward = _encounter.Reward;
            _hint.Text = $"经验 +{reward.Experience}   铜钱 +{reward.Coins}";
            if (reward.Levels > 0) _outcome.Text = $"胜利 · 升至 {growth.Level} 级";
            if (_encounter.Recruited is { } p) _outcome.Text = $"{p.Name} 入册 · {JadeUi.Element(p.Element).Title}系已开";
            else if (Rival != null) _outcome.Text = "胜出 · 未招降";
        }
        _waiting = false;
        _menu.Clear();
        foreach (var view in _actors.Values) view.Active = false;
        Session!.MarkEncounterConsumed();
        AppendLog(_outcome.Text);
        ScheduleFinish(won);
    }

    private void ScheduleFinish(bool won)
    {
        if (_finishTimer is null) return;
        _ending = true;
        _finishTimer.SetMeta("won", won);
        if (_finishTimer.IsStopped()) _finishTimer.Start(2);
    }

    private void AppendLog(string text) => _log.AppendText(text + "\n");
}
