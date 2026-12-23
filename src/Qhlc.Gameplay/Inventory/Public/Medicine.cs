using System.Text.Json;

namespace Qhlc.Inventory.Public;

/// <summary>剧情药品表。地图和战斗使用相同的缺口裁剪、数量检查与单次扣减规则。</summary>
public sealed record Medicine(int Id, string Name, int Hp, int Sp, int InitialCount)
{
    /// <summary>静态目录只读，编号来自剧情表，不是技能 ID 或装备表行号。</summary>
    public static IReadOnlyList<Medicine> All { get; } = Load();

    private static IReadOnlyList<Medicine> Load()
    {
        using var stream = typeof(Medicine).Assembly.GetManifestResourceStream("Qhlc.Inventory.medicines.json")
            ?? throw new InvalidDataException("缺少药品表");
        var items = JsonSerializer.Deserialize<Medicine[]>(stream);
        if (items is not { Length: > 0 } || items.Any(m => m.Id <= 0 || string.IsNullOrWhiteSpace(m.Name)
            || m.InitialCount < 0 || m.Hp < 0 || m.Sp < 0 || (m.Hp == 0 && m.Sp == 0))
            || items.DistinctBy(m => m.Id).Count() != items.Length)
            throw new InvalidDataException("药品编号、名称、恢复值或数量无效");
        return Array.AsReadOnly(items);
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
