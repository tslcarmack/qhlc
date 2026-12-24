using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>不携带金额的交易请求；住宿不允许附带商品。</summary>
public readonly record struct MarketOrder(MarketAction Action, int Item = 0, int Quantity = 1);
public enum MarketAction { Buy, Sell, Rest }

/// <summary>预览的铜钱变化从主角视角计，正数为收入。拒绝原因非空不可成交。</summary>
public readonly record struct MarketQuote(int UnitPrice, int Coins, string Refusal)
{
    public bool Allowed => string.IsNullOrEmpty(Refusal);
}

/// <summary>地图内的药铺、客栈和军需营。实时核对通行、折扣、背包和血气，不缓存 UI 报价。</summary>
public sealed class TownMarket(TownAccount account)
{
    private static FactionRules Rules => FactionRules.Default;
    private static MarketCatalog Catalog => MarketCatalog.Default;
    private FactionOffice Office => account.Growth.Factions;
    public bool InTown => account.Area == Rules.Town;
    public bool CanEnter => InTown || (account.Area == Rules.Camp && Office.HasPass);

    /// <summary>地图、背包与角色面板共享同一角色；试算不扣款、不回血。</summary>
    public MarketQuote Quote(MarketOrder order)
    {
        if (!CanEnter) return new(0, 0, "须持通行印进入军需营");
        var balance = account.Growth.Coins;
        if (order.Action == MarketAction.Rest)
        {
            if (!InTown || order.Quantity != 1 || order.Item != 0) return new(0, 0, "此处不能投宿");
            var s = account.Vitals;
            return new(Catalog.Lodging, -Catalog.Lodging, s.Hp <= 0 ? "倒地时无法投宿" :
                s.Hp == s.MaxHp && s.Sp == s.MaxSp ? "血气充盈，无需投宿" :
                balance < Catalog.Lodging ? "铜钱不足" : "");
        }

        var item = Catalog.Stock.SingleOrDefault(row => row.Item == order.Item);
        if (item == null || order.Quantity < 1 || order.Quantity > Catalog.BatchLimit ||
            order.Action is not (MarketAction.Buy or MarketAction.Sell)) return new(0, 0, "货号或数量无效");
        var held = account.Bag.CountOf(item.Item);
        if (order.Action == MarketAction.Sell)
        {
            int income = item.Sell * order.Quantity;
            return new(item.Sell, income, held < order.Quantity ? "行囊数量不足" :
                balance > int.MaxValue - income ? "铜钱已到上限" : "");
        }
        var discount = !InTown && Office.Patron is { } patron && patron.DiscountItem == item.Item ? patron.Discount : 0;
        var price = item.Buy - discount;
        if (price <= item.Sell) throw new InvalidDataException("军需折价不得低于或等于回收价");
        var cost = price * order.Quantity;
        return new(price, -cost, cost > balance ? "铜钱不足" :
            held > int.MaxValue - order.Quantity ? "行囊数量已到上限" : "");
    }

    /// <summary>只接受原始订单，按最新条件重新报价；失败不扣款、不改变血气或库存。</summary>
    public MarketQuote Execute(MarketOrder order)
    {
        var quote = Quote(order);
        if (!quote.Allowed) throw new InvalidOperationException(quote.Refusal);
        var change = order.Action switch
        {
            MarketAction.Buy => order.Quantity,
            MarketAction.Sell => -order.Quantity,
            _ => 0
        };
        account.Settle(quote.Coins, order.Item, change, order.Action == MarketAction.Rest);
        return quote;
    }
}
