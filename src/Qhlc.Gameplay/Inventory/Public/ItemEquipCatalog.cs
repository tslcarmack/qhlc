using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Inventory.Public;

/// <summary>Item.Dat 装备目录（EquipSlot 1..6）。</summary>
public sealed class ItemEquipCatalog : IEquipCatalog
{
    private readonly Dictionary<int, EquipmentItem> _byId;

    private readonly Dictionary<int, int> _npcWeapons = [];

    /// <summary>由启动入口传入同一资源目录的三张表。仅测试物品时可省略 NPC 外观。</summary>
    public ItemEquipCatalog(IReadOnlyList<ItemRecord> rows, WeapBodyTable? weapBody = null,
        IEnumerable<NpcRecord>? npcs = null)
    {
        if (weapBody != null && npcs != null)
            foreach (var npc in npcs)
                _npcWeapons.Add(npc.Id, ItemAppearance.NpcWeapon(npc, weapBody));

        var list = new List<EquipmentItem>();
        foreach (var r in rows)
        {
            if (!TryMapSlot(r.EquipSlot, out var slot))
                continue;
            var (atk, def, hp) = MapEffects(r);
            var weaponBlockId = ItemAppearance.PlayerWeapon(r, alternate: false);
            list.Add(new EquipmentItem(
                r.Id, r.Name, slot, weaponBlockId, r.Pack7, r.Pack8, atk, def, hp, ItemAppearance.PlayerWeapon(r, alternate: true)));
        }

        _byId = list.ToDictionary(i => i.Id);
        All = list;
    }

    public IReadOnlyList<EquipmentItem> All { get; }

    public bool TryGet(int itemId, out EquipmentItem item) =>
        _byId.TryGetValue(itemId, out item!);

    /// <summary>按 NPC 表编号而非模型编号查询其原生武器。</summary>
    public int NpcWeaponBlock(int npcId) => _npcWeapons.GetValueOrDefault(npcId);

    public EquipmentItem? DefaultWeaponForNpc(int npcId) => null;

    public static bool TryMapSlot(int itemEquipSlot, out EquipmentSlot slot)
    {
        slot = itemEquipSlot switch
        {
            1 => EquipmentSlot.Head,
            2 => EquipmentSlot.Body,
            3 => EquipmentSlot.Weapon,
            4 => EquipmentSlot.Wrist,
            5 => EquipmentSlot.Shoes,
            6 => EquipmentSlot.Accessory,
            _ => (EquipmentSlot)(-1),
        };
        return itemEquipSlot is >= 1 and <= 6;
    }

    private static (int Atk, int Def, int Hp) MapEffects(ItemRecord r)
    {
        int atk = 0, def = 0, hp = 0;
        Apply(r.Effect1Code, r.Effect1Value, ref atk, ref def, ref hp);
        Apply(r.Effect2Code, r.Effect2Value, ref atk, ref def, ref hp);
        return (atk, def, hp);
    }

    private static void Apply(int code, int value, ref int atk, ref int def, ref int hp)
    {
        switch (code)
        {
            case 210: atk += value; break;
            case 211: def += value; break;
            case 25:
            case 207: hp += value; break;
        }
    }
}
