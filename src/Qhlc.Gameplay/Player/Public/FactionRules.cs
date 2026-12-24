using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>剧情阵营编号固定，零表示未投效，不与本命属性或 NPC 表中的势力列混用。</summary>
public enum Faction { Neutral = 0, Wei = 1, Shu = 2, Wu = 3, Qun = 4 }

/// <summary>单方的初次委托与投效待遇。Item 为零要求普通胜利，否则在指定区域交物。</summary>
public sealed record FactionProfile(Faction Id, string Name, string Title, string Story, int Area, int Item,
    int Count, int Pay, int Rank, int DiscountItem, int Discount)
{
    public bool Patrol => Item == 0;
    public string Target => Patrol ? "讨伐流寇一次" : $"交付{Medicine.All.Single(m => m.Id == Item).Name} ×{Count}";
}

/// <summary>四方势力的公用地点、声望门槛与各家委托。所有金额为铜钱。</summary>
public sealed record FactionRules(int Town, int Camp, int PassRank, int OathRank, IReadOnlyList<FactionProfile> Houses)
{
    public static FactionRules Default { get; } = Load();

    /// <summary>中立没有委托与待遇，不能被选作投效对象。</summary>
    public FactionProfile Get(Faction id) => Houses.SingleOrDefault(h => h.Id == id)
        ?? throw new InvalidOperationException("没有这家势力");

    private static FactionRules Load()
    {
        using var stream = typeof(FactionRules).Assembly.GetManifestResourceStream("Qhlc.Player.factions.json")
            ?? throw new InvalidDataException("缺少势力表");
        var data = JsonSerializer.Deserialize<FactionRules>(stream,
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } });
        if (data == null || data.Town <= 0 || data.Camp <= 0 || data.Town == data.Camp ||
            data.PassRank <= 0 || data.OathRank <= 0 || data.Houses is not { Count: 4 } ||
            data.Houses.DistinctBy(h => h.Id).Count() != data.Houses.Count ||
            data.Houses.Any(h => !Enum.IsDefined(h.Id) || h.Id == Faction.Neutral ||
                string.IsNullOrWhiteSpace(h.Name) || string.IsNullOrWhiteSpace(h.Title) || string.IsNullOrWhiteSpace(h.Story) ||
                (h.Area != data.Town && h.Area != data.Camp) || h.Pay <= 0 || h.Rank <= 0 ||
                (long)h.Rank + data.OathRank < data.PassRank || (long)h.Rank + data.OathRank > int.MaxValue ||
                h.Discount <= 0 || !MarketCatalog.Default.Stock.Any(s => s.Item == h.DiscountItem && s.Buy - h.Discount > s.Sell) ||
                (h.Patrol ? h.Count != 0 : h.Count <= 0 || !Medicine.All.Any(m => m.Id == h.Item))))
            throw new InvalidDataException("势力、通行或委托配置错误");
        return data with { Houses = Array.AsReadOnly(data.Houses.ToArray()) };
    }
}
