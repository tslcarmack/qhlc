using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>一局单机旅程的组合根。场景只借用地图与背包，演练模式不创建此会话。</summary>
internal sealed class GameSession
{
    internal WorldSession World { get; }
    internal PlayerInventory Bag { get; }
    private readonly Dictionary<int, NpcRecord> _officers;
    private readonly IEquipCatalog _equipment;

    /// <summary>按武将表构造独立模型，名册预览、同行和单挑均不复用上一战受损的副本。</summary>
    internal NpcCharacter Officer(int id) => CompanionProfile.All[id].Create(_officers[id], _equipment);

    /// <summary>进入普通遭遇时按最新阵序创建队伍，地图上的玩家仍是原对象。</summary>
    internal Party Assemble() => new(World.Player, World.Player.Growth!.Companions.Deployed.Select(Officer).ToArray());

    /// <summary>原型阶段只有一张区域；读档不重新发放初始装备或结算上场奖励。</summary>
    internal GameSession(string assetsRoot, ResolvedContent source, IEquipCatalog equipment,
        string name, HeroElement element, CampaignSave? save = null)
    {
        var id = source.AllyNpcIds[0];
        var body = source.NpcIdToBlockId[id];
        var (hero, bag) = save == null
            ? (new PlayerCharacter(id, name.Trim(), body, new HeroGrowth(element), equipment), StarterInventory.Create(equipment))
            : save.Restore(id, body, equipment);
        if (save != null && save.AreaId != source.AreaId) throw new InvalidDataException("存档区域当前不可用");
        Bag = bag;
        if (save == null) Medicine.Supply(Bag);
        var area = source with { AllyNpcIds = [id], EnemyNpcIds = [source.EnemyNpcIds[0]] };
        var npcs = NpcTable.Load(assetsRoot);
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
        if (save == null) return;
        if (!World.Map.CanWalk(save.X, save.Y)) throw new InvalidDataException("存档位置不可通行");
        World.PlayerX = save.X;
        World.PlayerY = save.Y;
        World.MarkEncounterConsumed();
    }

    internal CampaignSave Snapshot() => CampaignSave.Capture(World.Content.AreaId, World.Player, Bag);
}
