using System.Text;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Integration.Tests;

/// <summary>验证章节只选择原始模板，未开放模板不进入背包或伙伴白名单。</summary>
[Trait("TraceId", "TEST-0020")]
public sealed class ChapterTemplateTests
{
    private static MemoryStream Json(string text) => new(Encoding.UTF8.GetBytes(text));

    /// <summary>发布包只嵌入一份章节清单，两个模块各自开放既有编号。</summary>
    [Fact]
    public void OneChapterSuppliesBothCatalogs()
    {
        var resources = typeof(Medicine).Assembly.GetManifestResourceNames();
        Assert.Contains("Qhlc.chapter.json", resources);
        Assert.DoesNotContain("Qhlc.Player.companions.json", resources);
        Assert.DoesNotContain("Qhlc.Inventory.medicines.json", resources);
        Assert.Equal(new[] { 12049, 14096, 14105, 14106, 14123 }, CompanionProfile.All.Keys.Order());
        Assert.Equal(new[] { 27007, 27034 }, Medicine.All.Select(m => m.Id));
    }

    [Fact]
    public void PlainMedicinesUseBothEffectSlotsInEitherOrder()
    {
        var templates = NtsTemplates.Default.Items.Where(i => i.Category == 18).ToArray();
        using var all = Json(System.Text.Json.JsonSerializer.Serialize(templates.Select(i => new { i.Id })));
        var drugs = Medicine.Load(all, templates);
        Assert.Equal(193, drugs.Count);
        var mixed = drugs.Single(m => m.Id == 27151);
        Assert.Equal((26, 36), (mixed.Hp, mixed.Sp));
        Assert.Equal((43, 10), (drugs.Single(m => m.Id == 27007).Hp, drugs.Single(m => m.Id == 27034).Sp));
        using var partial = Json("""[{"Id":27151,"Overrides":{"Sp":0}}]""");
        Assert.Throws<System.Text.Json.JsonException>(() => Medicine.Load(partial, templates));
        Assert.DoesNotContain(Medicine.All, m => m.Id == mixed.Id);
    }

    [Fact]
    public void IssuedSupplyUsesOriginalRecoveryAndPrices()
    {
        var bag = new PlayerInventory();
        Medicine.Supply(bag);
        Assert.Equal((5, 3), (bag.CountOf(27007), bag.CountOf(27034)));
        var hp = Medicine.All.Single(m => m.Id == 27007);
        var sp = Medicine.All.Single(m => m.Id == 27034);
        Assert.Equal(("金创药", 43, 0), (hp.Name, hp.Hp, hp.Sp));
        Assert.Equal(("灵泉药水", 0, 10), (sp.Name, sp.Hp, sp.Sp));
        using var source = Json("""{"Lodging":8,"BatchLimit":99,"Stock":[{"Item":27007},{"Item":27034}]}""");
        Assert.Equal(new[] { (20, 4), (5, 1) }, MarketCatalog.Load(source).Stock.Select(m => (m.Buy, m.Sell)));
        Assert.Equal(new[] { (20, 4), (5, 1) }, MarketCatalog.Default.Stock.Select(m => (m.Buy, m.Sell)));
    }

    [Theory]
    [InlineData("""[{"Id":99999}]""")]
    [InlineData("""[{"Id":27007},{"Id":27007}]""")]
    [InlineData("""[{"Id":47001}]""")]
    [InlineData("""[{"Id":27007,"InitialCount":-1}]""")]
    public void InvalidMedicineEntriesAreRejected(string input)
    {
        using var stream = Json(input);
        Assert.Throws<InvalidDataException>(() => Medicine.Load(stream, NtsTemplates.Default.Items));
    }

    [Fact]
    public void ChapterKeepsOriginalStatsAndDisallowsOverrides()
    {
        var all = CompanionProfile.All.Values;
        Assert.Equal(4, all.Select(p => p.Element).Distinct().Count());
        foreach (var p in all)
        {
            var n = p.Template;
            Assert.Equal((n.Element, n.Level, n.Hp, n.Sp, n.Atk, n.Def, n.Int, n.Agi),
                ((int)p.Element, p.Level, p.Hp, p.Sp, p.Attack, p.Defense, p.Intellect, p.Agility));
            Assert.Equal(new[] { n.Skill1, n.Skill2, n.Skill3 }.Where(id => id != 0), p.Skills);
            Assert.Equal(n.ModelId, p.Create(new StubEquipCatalog()).NpcBlockId);
        }
        using var boost = Json("""[{"Id":14096,"Route":"Invite","Story":"故人","Overrides":{"Level":1}}]""");
        Assert.Throws<System.Text.Json.JsonException>(() => CompanionProfile.Load(boost, NtsTemplates.Default.Npcs));
        using var price = Json("""{"Lodging":8,"BatchLimit":99,"Stock":[{"Item":27007,"Buy":10}]}""");
        Assert.Throws<System.Text.Json.JsonException>(() => MarketCatalog.Load(price));
    }

    [Fact]
    public void NoCaptureStopsDuelButNotInvitation()
    {
        var blocked = CompanionProfile.All[14096].Template with { NoCapture = true };
        using var duel = Json("""[{"Id":14096,"Route":"Duel","Story":"单挑"}]""");
        Assert.Throws<InvalidDataException>(() => CompanionProfile.Load(duel, [blocked]));
        using var invite = Json("""[{"Id":14096,"Route":"Invite","Story":"故人"}]""");
        Assert.Single(CompanionProfile.Load(invite, [blocked]));
    }
}
