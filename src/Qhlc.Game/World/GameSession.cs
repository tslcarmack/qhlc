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
    internal CampaignRegion Region { get; }
    internal NpcCharacter Speaker { get; }
    internal QuestJournal Journal { get; private set; }
    private readonly Dictionary<int, NpcRecord> _officers;
    private readonly IEquipCatalog _equipment;

    /// <summary>按武将表构造独立模型，名册预览、同行和单挑均不复用上一战受损的副本。</summary>
    internal NpcCharacter Officer(int id) => CompanionProfile.All[id].Create(_officers[id], _equipment);

    /// <summary>进入普通遭遇时按最新阵序创建队伍，地图上的玩家仍是原对象。</summary>
    internal Party Assemble() => new(World.Player, World.Player.Growth!.Companions.Deployed.Select(Officer).ToArray());

    /// <summary>换区使用当前快照构建独立候选会话。成功前不得改动原队伍的脚底位置。</summary>
    internal GameSession(string assetsRoot, ResolvedContent source, IEquipCatalog equipment,
        string name, HeroElement element, CampaignSave? save = null, int? destination = null)
    {
        var id = source.AllyNpcIds[0];
        var body = source.NpcIdToBlockId[id];
        var (hero, bag) = save == null
            ? (new PlayerCharacter(id, name.Trim(), body, new HeroGrowth(element), equipment), StarterInventory.Create(equipment))
            : save.Restore(id, body, equipment);
        Journal = save?.RestoreJournal() ?? new QuestJournal(QuestDefinition.Beacon, QuestProgress.New);
        var origin = CampaignRegion.Get(save?.AreaId ?? Journal.Quest.Home);
        Region = destination is int target ? origin.Travel(target) : origin;
        Bag = bag;
        if (save == null) Medicine.Supply(Bag);
        var area = source with
        {
            AreaId = Region.Id,
            SceneName = Region.Name,
            AllyNpcIds = [id],
            EnemyNpcIds = [source.EnemyNpcIds[0]]
        };
        var npcs = NpcTable.Load(assetsRoot);
        var model = npcs.Single(n => n.Id == Region.Speaker).ModelId;
        Speaker = new(Region.Speaker, Region.SpeakerName, 0, default, equipment, model)
        {
            FootX = Region.X,
            FootY = Region.Y
        };
        _equipment = equipment;
        _officers = npcs.Where(n => CompanionProfile.All.ContainsKey(n.Id)).ToDictionary(n => n.Id);
        if (_officers.Count != CompanionProfile.All.Count || _officers.Values.Any(n => n.ModelId <= 0))
            throw new InvalidDataException("武将模型数据不完整");
        var opponents = npcs.Where(r => r.Id == area.EnemyNpcIds[0])
            .Select(OpeningEncounter.Prepare).ToArray();
        var factory = new WorldSessionFactory(
            areaId => NtsMap.LoadFromGround(assetsRoot, areaId),
            scene => new CharacterRoster(scene, equipment, opponents));
        World = factory.Open(area, campaignParty: new Party(hero, []));
        if (World.MapNpcs.Count == 0) throw new InvalidDataException("当前地图缺少可用遭遇点");
        var tiles = new MapTileArchive(assetsRoot);
        if (!World.Map.CanWalk(Region.X, Region.Y) || !World.Map.CanWalk(World.PlayerX, World.PlayerY) ||
            (Region.Chest is { } chest && !World.Map.CanWalk(chest.X, chest.Y)) ||
            World.Map.Tiles.Count == 0 || World.Map.Tiles.Any(t => !tiles.TryReadJpeg(t.Scene, out var data) || data.Length == 0))
            throw new InvalidDataException("地图拼块或剧情位置不可用");
        if (save == null || destination != null) return;
        if (!World.Map.CanWalk(save.X, save.Y)) throw new InvalidDataException("存档位置不可通行");
        World.PlayerX = save.X;
        World.PlayerY = save.Y;
        World.MarkEncounterConsumed();
    }

    /// <summary>战后与角色一起保存。单挑只改名册，不能当作地图讨伐。</summary>
    internal void RecordBattle(bool won, bool duel) => Journal = Journal.AfterBattle(Region.Id, won, duel);

    /// <summary>让写盘与任务操作同步完成；返回前窗口不得接受另一条指令。</summary>
    internal void Execute(QuestCommand command, CampaignStore store) =>
        Journal = Journal.Commit(Region.Id, command, Bag, next => store.Write(Snapshot() with { Beacon = next }));

    internal CampaignSave Snapshot() => CampaignSave.Capture(Region.Id, World.Player, Bag, Journal.Progress);
}
