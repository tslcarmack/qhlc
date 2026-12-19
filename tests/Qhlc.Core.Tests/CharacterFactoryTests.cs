using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

public class CharacterFactoryTests
{
    private static ResolvedContent TestContent() =>
        new(
            10851,
            "test",
            new[] { 10001, 10002, 10003 },
            new[] { 10206, 10209 },
            new Dictionary<int, int>
            {
                [10001] = 2000,
                [10002] = 2000,
                [10003] = 2000,
                [10206] = 2000,
                [10209] = 2000,
            },
            new Dictionary<int, int> { [10206] = 1156, [10209] = 1066 });

    [Fact]
    [Trait("TraceId", "TEST-0005")]
    public void Factory_builds_three_allies()
    {
        var party = CharacterFactory.CreateParty(TestContent(), new StubEquipCatalog());
        Assert.Equal(3, party.Members.Count());
        Assert.Equal(10001, party.Leader.Id);
    }

    [Fact]
    [Trait("TraceId", "TEST-0005")]
    public void Factory_places_map_npcs_at_positions()
    {
        var content = TestContent();
        var positions = new List<(int X, int Y)> { (100, 200), (300, 400) };
        var npcs = CharacterFactory.CreateMapNpcs(content, new StubEquipCatalog(), positions);
        Assert.Equal(2, npcs.Count);
        Assert.Equal(10206, npcs[0].Id);
        Assert.Equal(100, npcs[0].FootX);
        Assert.Equal(200, npcs[0].FootY);
        Assert.Equal(10209, npcs[1].Id);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void Factory_assigns_npc_blocks_only_to_map_enemies()
    {
        var content = TestContent();
        var party = CharacterFactory.CreateParty(content, new StubEquipCatalog());
        Assert.All(party.Members, m => Assert.Equal(0, m.NpcBlockId));
        var npcs = CharacterFactory.CreateMapNpcs(
            content, new StubEquipCatalog(), [(1, 2), (3, 4)]);
        Assert.Equal(1156, npcs[0].NpcBlockId);
        Assert.Equal(1066, npcs[1].NpcBlockId);
        Assert.Equal(2000, npcs[0].BodyBlockId);
    }
}
