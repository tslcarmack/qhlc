using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.World.Public;

namespace Qhlc.Integration.Tests;

/// <summary>检查真实市价、持有上限、过期预览、军营准入及失败时的钱物与血气守恒。</summary>
[Trait("TraceId", "TEST-0020")]
public sealed class TownMarketTests
{
    private static readonly FactionRules Rules = FactionRules.Default;
    private static readonly MarketCatalog Prices = MarketCatalog.Default;
    private static readonly MarketItem Drug = Prices.Stock[0];
    private readonly PlayerInventory _bag = new();
    private readonly PlayerCharacter _hero = Hero(100);
    private int _writes;

    private static PlayerCharacter Hero(int coins, FactionProgress? profile = null) =>
        new(1, "明月", 2000, new HeroGrowth(HeroElement.Wind, coins: coins, factions: profile), new StubEquipCatalog());

    private TownMarket Market(PlayerCharacter? hero = null, bool broken = false) =>
        new(new TownAccount(hero ?? _hero, _bag, Rules.Town, () =>
        {
            if (broken) throw new IOException();
            _writes++;
        }));

    [Fact]
    public void HostsUseWholeImages()
    {
        var assets = NtsPaths.ResolveAssetsRoot();
        var npcs = NpcTable.Load(assets);
        var regions = new[] { CampaignRegion.Get(Rules.Town), CampaignRegion.Get(Rules.Camp) };
        Assert.Contains(regions[0].Residents, r => r.Role == ResidentRole.Inn);
        Assert.DoesNotContain(regions[1].Residents, r => r.Role == ResidentRole.Inn);
        Assert.All(regions, r =>
        {
            Assert.Contains(r.Residents, n => n.Role == ResidentRole.Trade);
            Assert.Contains(r.Residents, n => n.Role == ResidentRole.Office);
        });
        foreach (var id in regions.SelectMany(r => r.Residents).Select(n => n.Id).Distinct())
        {
            var host = new NpcCharacter(id, "掌柜", 0, default, new StubEquipCatalog(), npcs.Single(n => n.Id == id).ModelId);
            var actor = new ActorAnimator();
            actor.NotifyFacing(4);
            actor.Tick(0, host);
            Assert.True(actor.TryGetFrame(assets, host, out _, out _, out _) && actor.LastFrameUsedNpcWholeImage);
        }
    }

    [Theory]
    [InlineData(Faction.Wei)]
    [InlineData(Faction.Shu)]
    [InlineData(Faction.Wu)]
    [InlineData(Faction.Qun)]
    public void CampPriceRequiresPatronAndNoResaleProfit(Faction faction)
    {
        var order = new MarketOrder(MarketAction.Buy, Drug.Item);
        var closed = new TownMarket(new(_hero, _bag, Rules.Camp, () => Assert.Fail()));
        Assert.False(closed.CanEnter);
        Assert.Throws<InvalidOperationException>(() => closed.Execute(order));
        var hero = Hero(100, new(faction, 0, false, [faction]));
        var market = new TownMarket(new(hero, _bag, Rules.Camp, () => _writes++));
        var house = Rules.Get(faction);
        Assert.True(market.CanEnter);
        Assert.False(market.Quote(new(MarketAction.Rest)).Allowed);
        foreach (var row in Prices.Stock)
        {
            var buy = new MarketOrder(MarketAction.Buy, row.Item);
            Assert.Equal(row.Buy, Market(hero).Quote(buy).UnitPrice);
            var price = market.Execute(buy).UnitPrice;
            Assert.Equal(row.Buy - (row.Item == house.DiscountItem ? house.Discount : 0), price);
            Assert.True(price > market.Execute(new(MarketAction.Sell, row.Item)).UnitPrice);
        }
        Assert.True(hero.Growth!.Coins < 100);
        Assert.Empty(_bag.Entries);
    }

    [Fact]
    public void PreviewAndRejectedOrdersHaveNoSideEffects()
    {
        var market = Market();
        var order = new MarketOrder(MarketAction.Buy, Drug.Item, 2);
        Assert.Equal(-2 * Drug.Buy, market.Quote(order).Coins);
        foreach (var bad in new[] { order with { Item = 999 }, order with { Quantity = 0 }, order with { Quantity = -1 },
            order with { Quantity = int.MaxValue }, order with { Quantity = Prices.BatchLimit },
            order with { Action = MarketAction.Sell }, order with { Action = (MarketAction)99 }, order with { Action = MarketAction.Rest } })
            Assert.Throws<InvalidOperationException>(() => market.Execute(bad));
        Assert.Equal(0, _writes);
        Assert.Equal(100, _hero.Growth!.Coins);
        Assert.Empty(_bag.Entries);
        market.Execute(order);
        var sell = new MarketOrder(MarketAction.Sell, Drug.Item, 2);
        Assert.True(market.Quote(sell).Allowed);
        Assert.True(_bag.TryRemove(Drug.Item));
        Assert.Throws<InvalidOperationException>(() => market.Execute(sell));
        Assert.Equal(1, _writes);
        Assert.Equal(100 - Drug.Buy * 2, _hero.Growth.Coins);
        Assert.Equal(1, _bag.CountOf(Drug.Item));
    }

    [Fact]
    public void InventoryAndBalanceCannotOverflow()
    {
        Assert.True(_bag.TryAdd(Drug.Item, int.MaxValue));
        var hero = Hero(int.MaxValue);
        var market = Market(hero);
        Assert.Throws<InvalidOperationException>(() => market.Execute(new(MarketAction.Buy, Drug.Item)));
        Assert.Throws<InvalidOperationException>(() => market.Execute(new(MarketAction.Sell, Drug.Item)));
        Assert.Equal(int.MaxValue, _bag.CountOf(Drug.Item));
        Assert.Equal(int.MaxValue, hero.Growth!.Coins);
        Assert.Equal(0, _writes);
    }

    [Fact]
    public void FailedWritesUndoPurchasesSalesAndLodging()
    {
        _hero.SetCurrentVitals(10, 2);
        var before = _hero.EffectiveStats();
        _bag.TryAdd(Drug.Item);
        var market = Market(broken: true);
        Assert.Throws<IOException>(() => market.Execute(new(MarketAction.Buy, Drug.Item)));
        Assert.Throws<IOException>(() => market.Execute(new(MarketAction.Sell, Drug.Item)));
        Assert.Throws<IOException>(() => market.Execute(new(MarketAction.Rest)));
        Assert.Equal(100, _hero.Growth!.Coins);
        Assert.Equal(1, _bag.CountOf(Drug.Item));
        Assert.Equal(before, _hero.EffectiveStats());
    }

    [Fact]
    public void InnChargesOnceOnlyWhenNeeded()
    {
        var hero = Hero(Prices.Lodging);
        var market = Market(hero);
        var rest = new MarketOrder(MarketAction.Rest);
        Assert.False(market.Quote(rest).Allowed);
        hero.SetCurrentVitals(1, 0);
        market.Execute(rest);
        var full = hero.EffectiveStats();
        Assert.Equal((full.MaxHp, full.MaxSp), (full.Hp, full.Sp));
        Assert.Equal(0, hero.Growth!.Coins);
        hero.SetCurrentVitals(5, 0);
        Assert.Throws<InvalidOperationException>(() => market.Execute(rest));
        Assert.Equal(5, hero.EffectiveStats().Hp);
        Assert.Equal(1, _writes);
    }
}
