using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>一局单机旅程的组合根。场景只借用地图与背包，演练模式不创建此会话。</summary>
internal sealed class GameSession
{
    internal WorldSession World { get; }
    internal PlayerInventory Bag { get; }
    private readonly CampaignRoads _roads;
    internal IReadOnlyList<RoadGate> Gates { get; }
    internal CampaignRegion Region { get; }
    internal IReadOnlyDictionary<ResidentRole, NpcCharacter> Actors { get; }
    internal ChapterJournal Chapter { get; private set; }
    internal QuestJournal Journal { get; private set; }
    private readonly IEquipCatalog _equipment;

    /// <summary>按武将表构造独立模型，名册预览、同行和单挑均不复用上一战受损的副本。</summary>
    internal NpcCharacter Officer(int id) => CompanionProfile.All[id].Create(_equipment);

    /// <summary>进入普通遭遇时按最新阵序创建队伍，地图上的玩家仍是原对象。</summary>
    internal Party Assemble() => new(World.Player, World.Player.Growth!.Companions.Deployed.Select(Officer).ToArray());

    /// <summary>换区使用当前快照构建独立候选会话。成功前不得改动原队伍的脚底位置。</summary>
    internal GameSession(string assetsRoot, ResolvedContent source, IEquipCatalog equipment,
        string name, HeroElement element, CampaignSave? save = null, GameSession? origin = null)
    {
        var id = source.AllyNpcIds[0];
        var body = source.NpcIdToBlockId[id];
        var (hero, bag) = save == null
            ? (new PlayerCharacter(id, name.Trim(), body, new HeroGrowth(element), equipment), StarterInventory.Create(equipment))
            : save.Restore(id, body, equipment);
        Journal = save?.RestoreJournal() ?? new QuestJournal(QuestDefinition.Beacon, QuestProgress.New);
        Chapter = save?.RestoreChapter() ?? new(ChapterStage.Opening, Journal.Progress.Stage);
        _roads = origin?._roads ?? new CampaignRoads(new EveArchive(assetsRoot), NtsTemplates.For(assetsRoot).Scenes);
        RoadGate? crossing = null;
        if (origin != null)
        {
            if (save == null || save.AreaId != origin.Region.Id) throw new InvalidOperationException("出发地与当前地图不符");
            crossing = origin.Gates.SingleOrDefault(g => g.Contains(new(save.X, save.Y)))
                ?? throw new InvalidOperationException("尚未走到路口");
        }
        Region = CampaignRegion.Get(crossing?.Destination ?? save?.AreaId ?? Journal.Quest.Home);
        Bag = bag;
        if (save == null) Medicine.Supply(Bag);
        var area = source with
        {
            AreaId = Region.Id,
            SceneName = Region.Name,
            AllyNpcIds = [id],
            EnemyNpcIds = [source.EnemyNpcIds[0]]
        };
        var npcs = NtsTemplates.For(assetsRoot).Npcs;
        Actors = Region.Residents.ToDictionary(r => r.Role, r =>
            new NpcCharacter(r.Id, r.Name, 0, default, equipment, npcs.Single(n => n.Id == r.Id).ModelId)
            {
                FootX = r.Point.X,
                FootY = r.Point.Y
            });
        _equipment = equipment;
        var opponents = npcs.Where(r => r.Id == area.EnemyNpcIds[0])
            .Select(OpeningEncounter.Prepare).ToArray();
        var factory = new WorldSessionFactory(
            areaId => NtsMap.LoadFromGround(assetsRoot, areaId),
            scene => new CharacterRoster(scene, equipment, opponents));
        World = factory.Open(area, campaignParty: new Party(hero, []));
        if (World.MapNpcs.Count == 0) throw new InvalidDataException("当前地图缺少可用遭遇点");
        Gates = _roads.Bind(Region.Id, World.Map);
        var tiles = new MapTileArchive(assetsRoot);
        if (Region.Points.Any(p => !World.Map.CanWalk(p.X, p.Y)) || !World.Map.CanWalk(World.PlayerX, World.PlayerY) ||
            World.Map.Tiles.Count == 0 || World.Map.Tiles.Any(t => !tiles.TryReadJpeg(t.Scene, out var data) || data.Length == 0))
            throw new InvalidDataException("地图拼块或剧情位置不可用");
        if (crossing != null)
        {
            var entry = crossing.Arrival;
            if (!World.Map.CanWalk(entry.X, entry.Y) || Gates.Any(g => g.Contains(entry)))
                throw new InvalidDataException($"{Region.Id} 路口落点不可通行或与出口重叠");
            World.PlayerX = entry.X;
            World.PlayerY = entry.Y;
            hero.Facing = crossing.Facing;
            return;
        }
        if (save == null)
        {
            if (Region.Start is { } start)
            {
                World.PlayerX = start.X;
                World.PlayerY = start.Y;
            }
            return;
        }
        if (!World.Map.CanWalk(save.X, save.Y)) throw new InvalidDataException("存档位置不可通行");
        World.PlayerX = save.X;
        World.PlayerY = save.Y;
        World.MarkEncounterConsumed();
    }

    /// <summary>战后分别推进剧情和势力，单挑不计入普通讨伐。</summary>
    internal void RecordBattle(bool won, bool duel, bool lampEncounter)
    {
        if (lampEncounter)
        {
            Chapter = new(Chapter.AfterBattle(Region.Id, !duel, won), Journal.Progress.Stage);
            return;
        }
        Journal = Journal.AfterBattle(Region.District, won, duel);
        World.Player.Growth!.Factions.RecordBattle(Region.District, won, duel);
    }

    /// <summary>账户只绑定当前区域和角色，离开地图后与旧窗口一起释放。</summary>
    internal TownAccount CreateAccount(CampaignStore store) =>
        new(World.Player, Bag, Region.District, () => store.Write(Snapshot()));

    /// <summary>让写盘与任务操作同步完成；返回前窗口不得接受另一条指令。</summary>
    internal void Execute(QuestCommand command, CampaignStore store) =>
        Journal = Journal.Commit(Region.District, command, Bag, next => store.Write(Snapshot() with { Beacon = next }));

    internal CampaignSave Snapshot() => CampaignSave.Capture(Region.Id, World.Player, Bag, Journal.Progress)
        with
    { Chapter = Chapter.Stage };

    /// <summary>读完与跳过共用安全点。写盘失败保留开场，允许原地重试。</summary>
    internal void FinishOpening(CampaignStore store)
    {
        if (Chapter.Stage != ChapterStage.Opening) return;
        store.Write(Snapshot() with { Chapter = ChapterStage.Waiting });
        Chapter = new(ChapterStage.Waiting, Journal.Progress.Stage);
    }

    /// <summary>角色和剧情进度合成一个安全点，写盘成功才更新当前会话。</summary>
    internal void Advance(Resident resident, ChapterAction action, CampaignStore store)
    {
        var foot = new MapPoint(World.PlayerX, World.PlayerY);
        if (!Region.Residents.Contains(resident) || !resident.Point.InReach(foot))
            throw new InvalidOperationException("请再靠近一些");
        Chapter = ChapterSettlement.Commit(Snapshot(), World.Player, _equipment, resident.Id, action, store.Write);
    }
}
