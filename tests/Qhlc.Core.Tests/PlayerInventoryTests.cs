using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Core.Tests;

public class PlayerInventoryTests
{
    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void Swap_MovesPreviousBackToBag()
    {
        var rows = ItemTable.Load(NtsPaths.ResolveAssetsRoot());
        var cat = new ItemEquipCatalog(rows);
        var inv = new PlayerInventory(new[] { 10002, 10003 });
        var hero = new PlayerCharacter(
            1, "t", 2000, new CharacterStats(100, 100, 50, 50, 10, 10, 10, 10, 0), cat);
        Assert.True(EquipSwap.TryEquipFromBag(hero, inv, cat, 10002, out _));
        Assert.True(EquipSwap.TryEquipFromBag(hero, inv, cat, 10003, out _));
        Assert.Contains(inv.Entries, e => e.ItemId == 10002);
        Assert.DoesNotContain(inv.Entries, e => e.ItemId == 10003);
        Assert.True(hero.Loadout.TryGet(EquipmentSlot.Weapon, out var wid) && wid == 10003);
        Assert.Equal(113, hero.EffectiveStats().Atk);
    }
}
