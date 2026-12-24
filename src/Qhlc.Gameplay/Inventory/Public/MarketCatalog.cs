using System.Text.Json;

namespace Qhlc.Inventory.Public;

/// <summary>药铺、军需营和客栈共用的铜钱表。仅目录中的剧情药品可交易。</summary>
public sealed record MarketCatalog(int Lodging, int BatchLimit, IReadOnlyList<MarketItem> Stock)
{
    private sealed record Config(int Lodging, int BatchLimit, Price[] Stock);
    private sealed record Price(int Item);

    public static MarketCatalog Default { get; } = LoadDefault();

    private static MarketCatalog LoadDefault()
    {
        using var stream = typeof(MarketCatalog).Assembly.GetManifestResourceStream("Qhlc.Inventory.market.json")
            ?? throw new InvalidDataException("缺少市价表");
        return Load(stream);
    }

    /// <summary>只上架章节指定的药品。买卖基价只读原表，仍须满足防套利和批量金额上限。</summary>
    public static MarketCatalog Load(Stream stream)
    {
        var data = JsonSerializer.Deserialize<Config>(stream, new JsonSerializerOptions
        {
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
        });
        if (data == null || data.Lodging <= 0 || data.BatchLimit is < 1 or > 99 ||
            data.Stock is not { Length: > 0 } || data.Stock.Any(s => s == null) ||
            data.Stock.DistinctBy(s => s.Item).Count() != data.Stock.Length)
            throw new InvalidDataException("住宿、限购数量或货号无效");

        var stock = new List<MarketItem>();
        foreach (var row in data.Stock)
        {
            var item = Medicine.All.SingleOrDefault(m => m.Id == row.Item)?.Template
                ?? throw new InvalidDataException($"未开放交易的药品 {row.Item}");
            var buy = item.BuyPrice;
            var sell = item.SellPrice;
            const int noResale = 0x10;
            if ((item.RestrictionFlags & noResale) != 0 || sell <= 0 || buy <= sell || buy > int.MaxValue / data.BatchLimit)
                throw new InvalidDataException($"物品 {item.Id} 禁售或市价无效");
            stock.Add(new(item.Id, buy, sell));
        }
        return new(data.Lodging, data.BatchLimit, stock.AsReadOnly());
    }
}

/// <summary>买入、卖出均从玩家视角描述；Item 是物品表编号。</summary>
public sealed record MarketItem(int Item, int Buy, int Sell)
{
    public Medicine Medicine => Medicine.All.Single(m => m.Id == Item);
}
