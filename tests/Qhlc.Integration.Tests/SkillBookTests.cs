using System.Text.Json;
using System.Text.Json.Nodes;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Save.Public;

namespace Qhlc.Integration.Tests;

/// <summary>用图谱、角色和真实磁盘档验证研习的准入、点数守恒及迁移。</summary>
[Trait("TraceId", "TEST-0017")]
public sealed class SkillBookTests
{
    [Fact]
    public void EveryNodeIsReachableAndMatchesItsActiveSkill()
    {
        var tree = SkillTree.Default;
        Assert.Equal(59, tree.Nodes.Count);
        var rows = BattleSkill.Supported(SkillTable.Load(NtsPaths.ResolveAssetsRoot())).ToDictionary(s => s.Row.Id);
        foreach (var element in Enum.GetValues<HeroElement>())
        {
            var book = new SkillBook(element, 500, []);
            foreach (var n in tree.Nodes.Values.Where(n => n.Element == element).OrderBy(n => n.Row))
            {
                Assert.Equal((int)element, rows[n.Id].Row.Kind);
                while (book.Ranks.GetValueOrDefault(n.Id) < n.MaxRank) Assert.True(book.Study(n.Id));
                Assert.Equal(StudyBlock.Maximum, book.Check(n.Id));
            }
            Assert.Equal(tree.Slots, book.Equipped.Count);
            Assert.Equal(500, book.Remaining + book.Spent);
            book.Reset();
            Assert.Equal(500, book.Remaining);
            Assert.Single(book.Equipped);
        }
    }

    [Theory]
    [InlineData(99999)]
    [InlineData(10003)]
    [InlineData(11001)]
    public void InvalidParentOrCycleFailsAtLoad(int parent)
    {
        using var stream = typeof(SkillTree).Assembly.GetManifestResourceStream("Qhlc.Player.skills.json")!;
        var rows = NtsTemplates.Default.Skills.Select(s => s.Id == 10003 ? s with { PrerequisiteSkillId = parent } : s);
        Assert.Throws<InvalidDataException>(() => SkillTree.Load(stream, rows));
    }

    [Theory]
    [InlineData(13011)]
    [InlineData(13012)]
    public void EitherWindBranchUnlocksVitality(int parent)
    {
        var book = new HeroGrowth(HeroElement.Wind, 100).PlanSkills();
        foreach (var id in new[] { 13003, 13005, 13008 }) Assert.True(book.Study(id));
        Assert.Equal(StudyBlock.Maximum, book.Check(13008));
        Assert.Equal(StudyBlock.Prerequisite, book.Check(13014));
        Assert.True(book.Study(parent));
        Assert.True(book.Study(13014));
        Assert.False(book.Toggle(13014));
        Assert.True(book.Toggle(13001));
        Assert.True(book.Toggle(13014));
    }

    [Fact]
    public void EarthUsesDatEdgesAndCrossStudyDoublesOnlyFirstCost()
    {
        var book = new SkillBook(HeroElement.Fire, 100, [HeroElement.Earth]);
        foreach (var id in new[] { 10001, 10003, 10005 }) Assert.True(book.Study(id));
        Assert.Equal(22, book.Spent);
        Assert.Equal(StudyBlock.Prerequisite, book.Check(10006));
        Assert.True(book.Study(10008));
        Assert.True(book.Study(10008));
        Assert.Equal(43, book.Spent);
        Assert.True(book.Study(10012));
        Assert.Equal(79, book.Spent);
        book.Reset();
        Assert.Equal(100, book.Remaining);
    }

    [Fact]
    public void CrossStudyRequiresAcquaintanceAndActualBudget()
    {
        var hero = new HeroGrowth(HeroElement.Fire, 2);
        Assert.Equal(StudyBlock.Element, hero.PlanSkills().Check(11001));
        var draft = new SkillBook(hero.Element, 3, [HeroElement.Water]);
        Assert.True(draft.Study(11001));
        Assert.Equal(1, draft.Remaining);
        Assert.Equal(StudyBlock.Points, draft.Check(11002));
        Assert.Throws<InvalidDataException>(() => hero.CommitSkills(draft));
        draft.Reset();
        Assert.Equal(3, draft.Remaining);
        Assert.False(draft.Toggle(12001));
        Assert.False(draft.Study(99999));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LegacyFileWithoutSkillFieldsConvertsOnlyOnWrite(int version)
    {
        var dir = Directory.CreateTempSubdirectory("qhlc-skill-");
        try
        {
            var path = Path.Combine(dir.FullName, "campaign.json");
            var catalog = new StubEquipCatalog();
            var hero = new PlayerCharacter(1, "行舟", 2000, new HeroGrowth(HeroElement.Earth, 4), catalog);
            var file = CampaignSave.Capture(2, hero, new());
            var old = JsonSerializer.SerializeToNode(file with { Version = version })!.AsObject();
            old.Remove("SkillRanks");
            old.Remove("Loadout");
            File.WriteAllText(path, old.ToJsonString());
            var store = new CampaignStore(path);
            var (restored, bag) = store.Read(s => s.Restore(1, 2000, catalog));
            Assert.Equal(version == 1, bag.Entries.Any());
            Assert.Equal(old.ToJsonString(), File.ReadAllText(path));
            var growth = restored.Growth!;
            var plan = growth.PlanSkills();
            Assert.True(plan.Study(10002));
            Assert.False(plan.Study(10003));
            Assert.Equal(3, growth.SkillPoints);
            Assert.True(plan.Toggle(10001));
            growth.CommitSkills(plan);
            plan.Reset();
            Assert.Equal(0, growth.SkillPoints);
            store.Write(CampaignSave.Capture(2, restored, bag));
            var again = new CampaignStore(path).Read(s => s.Restore(1, 2000, catalog)).Hero.Growth!;
            Assert.Equal(10002, Assert.Single(again.Loadout));
            Assert.Equal(0, again.SkillPoints);
            Assert.Equal(1, again.SkillRanks[10001]);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void RankDoesNotReduceOriginalSpCostInAutoPreviewOrSettlement()
    {
        var growth = new HeroGrowth(HeroElement.Fire, 5);
        var plan = growth.PlanSkills();
        Assert.True(plan.Study(12002));
        Assert.True(plan.Study(12002));
        Assert.True(plan.Toggle(12001));
        growth.CommitSkills(plan);
        var catalog = new StubEquipCatalog();
        var hero = new PlayerCharacter(1, "行舟", 2000, growth, catalog);
        hero.SetCurrentVitals(100, 12);
        var enemy = new NpcCharacter(2, "流寇", 2000, new(200, 200, 30, 30, 2, 1, 1, 1, 0), catalog);
        var battle = new BattleEncounter(new Party(hero, []), [enemy], SkillTable.Load(NtsPaths.ResolveAssetsRoot()),
            [[12001]], [[12002]], true, rehearsalLevel: 10).Battle;
        battle.BeginInteractiveRound();
        var actor = battle.CurrentActor!;
        Assert.Equal(12002, Assert.Single(actor.Skills));
        var action = battle.PlanFor(actor);
        Assert.Equal(12002, action.SkillId);
        var foe = Assert.Single(battle.PreviewSkillTargets(action));
        Assert.Equal(2, battle.Skills[12002].For(actor).Level);
        Assert.Equal(1, battle.Skills[12002].For(foe).Level);
        Assert.Equal(12, foe.SpCost(battle.Skills[12002]));
        Assert.Equal(12, actor.Sp);
        battle.ExecuteAction(action, new Random(1));
        Assert.Equal(0, actor.Sp);
    }

    [Fact]
    public void MalformedRanksAndLoadoutsCannotRestore()
    {
        var catalog = new StubEquipCatalog();
        var hero = new PlayerCharacter(1, "行舟", 2000, new HeroGrowth(HeroElement.Fire, 2), catalog);
        var save = CampaignSave.Capture(2, hero, new());
        foreach (var invalid in new[] { save with { SkillRanks = null }, save with { Loadout = [] },
            save with { Loadout = [12002] }, save with { Loadout = [12001, 12001] },
            save with { SkillRanks = new() { [12001] = 3 } }, save with { SkillRanks = new() { [12001] = 1, [12004] = 1 } } })
            Assert.Throws<InvalidDataException>(() => invalid.Restore(1, 2000, catalog));
    }
}
