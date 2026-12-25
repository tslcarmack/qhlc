using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;

namespace Qhlc.Save.Public;

/// <summary>七版增加首章进度；旧旅程跳过序章，保留原烽火任务与位置。</summary>
public sealed record CampaignSave(int Version, int AreaId, string Name, HeroElement Element,
    int Level, int Experience, int Coins, StatPoints Spent, int Hp, int Sp, int X, int Y,
    int[] Equipment, Dictionary<int, int> Bag, Dictionary<int, int>? SkillRanks, int[]? Loadout,
    int[]? Companions, int[]? Deployed, QuestProgress? Beacon, FactionProgress? Factions)
{
    public const int CurrentVersion = 7;
    public ChapterStage? Chapter { get; init; } = ChapterStage.Waiting;

    /// <summary>旧版本不读取新字段；新版本的空值、未知阶段和越过烽火的进度均拒绝。</summary>
    public ChapterJournal RestoreChapter() => new(Version < 7 ? ChapterStage.Waiting :
        Chapter ?? throw new InvalidDataException("缺少首章进度"), RestoreJournal().Progress.Stage);

    /// <summary>旧档独立于新字段恢复，五版缺失或路线不合法均不得重置为未接取。</summary>
    public QuestJournal RestoreJournal() => new(QuestDefinition.Beacon, Version < 5 ? QuestProgress.New
        : Beacon ?? throw new InvalidDataException("缺少烽火委托记录"));

    /// <summary>只在地图安全点捕获，演练角色不能写入剧情档。</summary>
    public static CampaignSave Capture(int areaId, PlayerCharacter hero, PlayerInventory bag, QuestProgress? beacon = null)
    {
        var growth = hero.Growth ?? throw new InvalidOperationException("演练不写入剧情存档");
        var stats = hero.EffectiveStats();
        return new(CurrentVersion, areaId, hero.Name, growth.Element, growth.Level, growth.Experience,
            growth.Coins, growth.Spent, stats.Hp, stats.Sp, hero.FootX, hero.FootY,
            hero.Loadout.Equipped.Values.ToArray(), bag.Entries.ToDictionary(e => e.ItemId, e => e.Count),
            new(growth.SkillRanks), growth.Loadout.ToArray(),
            growth.Companions.Known.ToArray(), growth.Companions.Deployed.ToArray(), beacon ?? QuestProgress.New,
            growth.Factions.Progress);
    }

    /// <summary>在独立对象中校验并恢复。调用方确认地图和位置后才可替换当前会话。</summary>
    public (PlayerCharacter Hero, PlayerInventory Bag) Restore(int heroId, int bodyBlock, IEquipCatalog catalog)
    {
        if (Version is < 1 or > CurrentVersion) throw new NotSupportedException($"不支持剧情存档版本 {Version}");
        if (Version >= 3 && (SkillRanks == null || Loadout == null)) throw new InvalidDataException("缺少个人特技");
        if (Version >= 4 && (Companions == null || Deployed == null)) throw new InvalidDataException("缺少武将名册");
        _ = RestoreChapter();
        if (Equipment == null || Bag == null || AreaId <= 0 || X < 0 || Y < 0)
            throw new InvalidDataException("存档字段不完整");
        var growth = new HeroGrowth(Element, Level, Experience, Coins, Spent,
            Version >= 3 ? SkillRanks : null, Version >= 3 ? Loadout : null,
            Version >= 4 ? Companions : null, Version >= 4 ? Deployed : null,
            Version < 6 ? null : Factions ?? throw new InvalidDataException("缺少势力履历"));
        var hero = new PlayerCharacter(heroId, Name, bodyBlock, growth, catalog) { FootX = X, FootY = Y };
        foreach (var id in Equipment)
        {
            if (!catalog.TryGet(id, out var item) || hero.Loadout.TryGet(item.Slot, out _) || !hero.TryEquip(id, out _))
                throw new InvalidDataException($"装备编号或槽位无效：{id}");
        }
        var stats = hero.EffectiveStats();
        if (Hp < 1 || Hp > stats.MaxHp || Sp < 0 || Sp > stats.MaxSp)
            throw new InvalidDataException("存档生命或能量越界");
        hero.SetCurrentVitals(Hp, Sp);
        var bag = new PlayerInventory();
        foreach (var (id, count) in Bag)
        {
            var medicine = Version >= 2 && Medicine.All.Any(m => m.Id == id);
            if ((!medicine && !catalog.TryGet(id, out _)) || !bag.TryAdd(id, count))
                throw new InvalidDataException($"背包记录无效：{id}");
        }
        if (Version == 1) Medicine.Supply(bag);
        return (hero, bag);
    }
}
