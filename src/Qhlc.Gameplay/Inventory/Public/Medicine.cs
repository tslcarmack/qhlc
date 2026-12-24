using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Inventory.Public;

/// <summary>原表恢复药按章节清单开放。地图、战斗和商店共享同一份只读目录。</summary>
public sealed record Medicine(int Id, string Name, int Hp, int Sp, int InitialCount, ItemRecord Template)
{
    private sealed record Entry(int Id, int InitialCount, string? DisplayName);

    /// <summary>只开放章节清单中的物品，不把所有原表药品自动放入存档白名单。</summary>
    public static IReadOnlyList<Medicine> All { get; } = LoadDefault();

    private static IReadOnlyList<Medicine> LoadDefault()
    {
        using var stream = typeof(Medicine).Assembly.GetManifestResourceStream("Qhlc.chapter.json")
            ?? throw new InvalidDataException("缺少章节配置");
        using var chapter = JsonDocument.Parse(stream);
        if (!chapter.RootElement.TryGetProperty("Medicines", out var entries))
            throw new InvalidDataException("章节配置缺少 Medicines");
        return Load(entries, NtsTemplates.Default.Items);
    }

    /// <summary>按 Item.Id 读取原表药效，章节仅指定名称和发放数量。</summary>
    public static IReadOnlyList<Medicine> Load(Stream stream, IEnumerable<ItemRecord> templates)
    {
        using var entries = JsonDocument.Parse(stream);
        return Load(entries.RootElement, templates);
    }

    // 只解析本模块的数组；内嵌章节和独立清单使用相同的字段校验。
    private static IReadOnlyList<Medicine> Load(JsonElement entries, IEnumerable<ItemRecord> templates)
    {
        var rows = entries.Deserialize<Entry[]>(new JsonSerializerOptions
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        });
        if (rows is not { Length: > 0 } || rows.Any(r => r == null || r.Id <= 0 || r.InitialCount < 0)
            || rows.DistinctBy(r => r.Id).Count() != rows.Length)
            throw new InvalidDataException("药品编号或初始数量无效");

        var ids = rows.Select(r => r.Id).ToHashSet();
        var source = templates.Where(t => ids.Contains(t.Id)).ToDictionary(t => t.Id);
        var items = new List<Medicine>();
        foreach (var row in rows)
        {
            if (!source.TryGetValue(row.Id, out var item))
                throw new InvalidDataException($"Item.Dat 缺少药品 {row.Id}");
            var recovery = ReadRecovery(item);
            var name = row.DisplayName ?? item.Name;
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidDataException($"药品 {row.Id} 名称无效");
            items.Add(new(row.Id, name, recovery.Hp, recovery.Sp, row.InitialCount, item));
        }
        return items.AsReadOnly();
    }

    // 仅接纳地图和战斗均可使用的普通恢复药。专用行为及其他效果码不能按属性偏移换算。
    private static Recovery ReadRecovery(ItemRecord item)
    {
        const int medicineCategory = 18, noBattle = 0x04;
        if (item.Category != medicineCategory || item.UseAction != 0 || (item.ExtraFlags & noBattle) != 0)
            throw new InvalidDataException($"物品 {item.Id} 不是通用恢复药");
        int hp = 0, sp = 0;
        Apply(item.Effect1Code, item.Effect1Value);
        Apply(item.Effect2Code, item.Effect2Value);
        if (hp == 0 && sp == 0) throw new InvalidDataException($"药品 {item.Id} 无恢复效果");
        return new(hp, sp);

        void Apply(int code, int value)
        {
            if (code == 0) return;
            const int baseline = 100;
            if (value <= baseline || code is not (25 or 26))
                throw new InvalidDataException($"药品 {item.Id} 含不支持的效果 {code}:{value}");
            if (code == 25) hp = checked(hp + (value - baseline));
            else sp = checked(sp + (value - baseline));
        }
    }

    /// <summary>仅供新旅程和一版旧档初始化；二版空背包不得补发。</summary>
    public static void Supply(PlayerInventory bag)
    {
        foreach (var item in All)
            if (item.InitialCount > 0 && !bag.TryAdd(item.Id, item.InitialCount))
                throw new InvalidDataException("初始药品数量越界");
    }

    /// <summary>未持有、已倒地或无需恢复时返回零；预览不修改角色和背包。</summary>
    public Recovery Preview(PlayerInventory bag, int hp, int maxHp, int sp, int maxSp) =>
        hp <= 0 || bag.CountOf(Id) == 0 ? default :
            new(Math.Clamp(maxHp - hp, 0, Hp), Math.Clamp(maxSp - sp, 0, Sp));

    /// <summary>按真实目录及最新数值复核，只有扣减成功才能应用返回的正数增量。</summary>
    public static Recovery Consume(PlayerInventory bag, int id, int hp, int maxHp, int sp, int maxSp)
    {
        var item = All.FirstOrDefault(m => m.Id == id);
        if (item == null) return default;
        var result = item.Preview(bag, hp, maxHp, sp, maxSp);
        return result != default && bag.TryRemove(id) ? result : default;
    }
}

/// <summary>一次用药实际增加的生命、气力点数，均非负。</summary>
public readonly record struct Recovery(int Hp, int Sp);
