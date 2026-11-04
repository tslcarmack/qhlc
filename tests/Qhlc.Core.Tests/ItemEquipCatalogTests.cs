using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;

namespace Qhlc.Core.Tests;

public class ItemEquipCatalogTests
{
    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void ShortKnife_MapsToWeaponAtk102()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        var cat = new ItemEquipCatalog(ItemTable.Load(root), WeapBodyTable.Load(root));
        Assert.True(cat.TryGet(10002, out var item));
        Assert.Equal(EquipmentSlot.Weapon, item.Slot);
        Assert.Equal(102, item.AtkBonus);
        Assert.Equal(1039, item.WeaponBlockId);
        Assert.Equal("短刀", item.Name);
    }

    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void NonEquipOrFashion_NotInAll()
    {
        var rows = ItemTable.Load(NtsPaths.ResolveAssetsRoot());
        var cat = new ItemEquipCatalog(rows);
        Assert.DoesNotContain(cat.All, i => i.Id == 0);
        Assert.All(cat.All, i => Assert.True(
            i.Slot is EquipmentSlot.Head or EquipmentSlot.Body or EquipmentSlot.Weapon
                or EquipmentSlot.Wrist or EquipmentSlot.Shoes or EquipmentSlot.Accessory));
    }
}
