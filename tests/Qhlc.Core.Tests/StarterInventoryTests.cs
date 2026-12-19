using Qhlc.Core.Public;
using Qhlc.Inventory.Public;

namespace Qhlc.Core.Tests;

public class StarterInventoryTests
{
    [Fact]
    public void Starting_gear_keeps_priority_ids_and_one_additional_item_per_slot()
    {
        static ItemRecord Row(int id, int slot) => new(id, "item", 0, slot, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var catalog = new ItemEquipCatalog([Row(10003, 3), Row(17, 3), Row(10002, 1), Row(18, 1), Row(19, 1), Row(21, 0)]);
        var inventory = StarterInventory.Create(catalog);
        Assert.Equal(new[] { 10002, 10003, 18, 17 }, inventory.Entries.Select(entry => entry.ItemId));
        Assert.All(inventory.Entries, entry => Assert.Equal(1, entry.Count));
    }
}
