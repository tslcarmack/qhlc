using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Save.Public;

/// <summary>剧情存档。二版背包允许药品；一版只在恢复时补给。坐标是地图脚底像素。</summary>
public sealed record CampaignSave(int Version, int AreaId, string Name, HeroElement Element,
    int Level, int Experience, int Coins, StatPoints Spent, int Hp, int Sp, int X, int Y,
    int[] Equipment, Dictionary<int, int> Bag)
{
    public const int CurrentVersion = 2;

    /// <summary>只在地图安全点捕获，演练角色不能写入剧情档。</summary>
    public static CampaignSave Capture(int areaId, PlayerCharacter hero, PlayerInventory bag)
    {
        var growth = hero.Growth ?? throw new InvalidOperationException("演练不写入剧情存档");
        var stats = hero.EffectiveStats();
        return new(CurrentVersion, areaId, hero.Name, growth.Element, growth.Level, growth.Experience,
            growth.Coins, growth.Spent, stats.Hp, stats.Sp, hero.FootX, hero.FootY,
            hero.Loadout.Equipped.Values.ToArray(), bag.Entries.ToDictionary(e => e.ItemId, e => e.Count));
    }

    /// <summary>在独立对象中校验并恢复。调用方确认地图和位置后才可替换当前会话。</summary>
    public (PlayerCharacter Hero, PlayerInventory Bag) Restore(int heroId, int bodyBlock, IEquipCatalog catalog)
    {
        if (Version is not (1 or CurrentVersion)) throw new NotSupportedException($"不支持剧情存档版本 {Version}");
        if (Equipment == null || Bag == null || AreaId <= 0 || X < 0 || Y < 0)
            throw new InvalidDataException("存档字段不完整");
        var growth = new HeroGrowth(Element, Level, Experience, Coins, Spent);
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
            var medicine = Version == CurrentVersion && Medicine.All.Any(m => m.Id == id);
            if ((!medicine && !catalog.TryGet(id, out _)) || !bag.TryAdd(id, count))
                throw new InvalidDataException($"背包记录无效：{id}");
        }
        if (Version == 1) Medicine.Supply(bag);
        return (hero, bag);
    }
}
