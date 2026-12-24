using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>地图角色基类，持有基础属性、装备和当前位置。战斗读取装备加成后的属性。</summary>
public abstract class Character
{
    private readonly IEquipCatalog _catalog;
    protected Character(
        int id, string name, int bodyBlockId, CharacterStats baseStats, IEquipCatalog catalog,
        int npcBlockId = 0)
    {
        Id = id;
        Name = name;
        BodyBlockId = bodyBlockId;
        NpcBlockId = npcBlockId;
        BaseStats = baseStats;
        _catalog = catalog;
        Loadout = new EquipmentLoadout();
    }

    public int Id { get; }
    public string Name { get; }
    /// <summary>玩家身体块编号；敌方分层回退仍为 2000，不得填入 001 整图块。</summary>
    public int BodyBlockId { get; }
    /// <summary>地图敌人和剧情武将的 001 整图块编号；分层角色为 0。地图与战斗视图据此选择整图或分层合成。</summary>
    public int NpcBlockId { get; }
    public CharacterStats BaseStats { get; protected set; }
    public EquipmentLoadout Loadout { get; }
    /// <summary>地图上的脚底像素横坐标，碰撞和绘制使用相同的定位点。</summary>
    public int FootX { get; set; }
    public int FootY { get; set; }
    public int Facing { get; set; } = 4;
    public BehaviorState Behavior { get; set; } = BehaviorState.Idle;

    /// <summary>更新装备槽并根据生命上限差值调整当前生命，已阵亡角色保持零生命。</summary>
    public bool TryEquip(int itemId, out string error)
    {
        error = "";
        if (!_catalog.TryGet(itemId, out var item))
        {
            error = $"unknown item {itemId}";
            return false;
        }
        var before = EffectiveStats();
        Loadout.Set(item.Slot, item.Id);
        var maxHp = EffectiveStats().MaxHp;
        var hp = before.Hp == 0 ? 0 : Math.Clamp(before.Hp + maxHp - before.MaxHp, 1, maxHp);
        BaseStats = BaseStats with { Hp = hp };
        return true;
    }

    /// <summary>叠加当前装备加成，供属性窗口和战斗单位映射使用。</summary>
    public CharacterStats EffectiveStats() => WithEquipment(BaseStats);

    /// <summary>基于假定的基础值预览装备加成，不改动角色或装备槽。</summary>
    protected CharacterStats WithEquipment(CharacterStats s)
    {
        var atk = s.Atk;
        var def = s.Def;
        var maxHp = s.MaxHp;
        foreach (var id in Loadout.Equipped.Values)
        {
            if (!_catalog.TryGet(id, out var it))
                continue;
            atk += it.AtkBonus;
            def += it.DefBonus;
            maxHp += it.HpBonus;
        }
        var hp = Math.Min(s.Hp, maxHp);
        return s with { Atk = atk, Def = def, MaxHp = maxHp, Hp = hp };
    }

    /// <summary>战后同步当前生命与 SP，按角色有效上限裁剪。</summary>
    public void SetCurrentVitals(int hp, int sp)
    {
        BaseStats = BaseStats with
        {
            Hp = Math.Clamp(hp, 0, EffectiveStats().MaxHp),
            Sp = Math.Clamp(sp, 0, BaseStats.MaxSp),
        };
    }

    private static readonly IReadOnlyDictionary<int, int> EmptyPartOverrides =
        new Dictionary<int, int>();

    /// <summary>将穿戴信息转换为合成人物帧需要的外观资源编号，并带上当前 <see cref="NpcBlockId"/>。</summary>
    public AppearanceLayers GetAppearanceLayers()
    {
        var weaponBlockId = NpcBlockId > 0 ? _catalog.NpcWeaponBlock(Id) : 0;
        if (Loadout.TryGet(EquipmentSlot.Weapon, out var wid)
            && _catalog.TryGet(wid, out var w))
            weaponBlockId = BodyBlockId / 1000 == 3 ? w.AlternateWeaponBlockId : w.WeaponBlockId;
        return new AppearanceLayers(BodyBlockId, weaponBlockId, EmptyPartOverrides, NpcBlockId);
    }

    public AppearanceBlocks GetAppearanceBlocks()
    {
        var layers = GetAppearanceLayers();
        return new AppearanceBlocks(layers.BodyBlockId, layers.WeaponBlockId);
    }

    public virtual void TickBehavior(double dt) { }
}
