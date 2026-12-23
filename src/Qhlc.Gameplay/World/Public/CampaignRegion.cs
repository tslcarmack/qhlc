using System.Text.Json;

namespace Qhlc.World.Public;

/// <summary>剧情区域的有向出口和固定事件点。坐标为地图脚底像素，人物用 Npc.Dat 编号。</summary>
public sealed record CampaignRegion(int Id, string Name, int Exit, int Speaker, string SpeakerName,
    int X, int Y, MapPoint? Chest)
{
    private static readonly IReadOnlyDictionary<int, CampaignRegion> Regions = Load();

    /// <summary>新建、跨区和续玩统一从白名单取区域，不让档案直接指定资源路径。</summary>
    public static CampaignRegion Get(int id) => Regions.TryGetValue(id, out var region)
        ? region : throw new InvalidDataException($"未知剧情区域 {id}");

    /// <summary>只允许从本区配置的出口前往相邻区域。</summary>
    public CampaignRegion Travel(int destination) => destination == Exit ? Get(destination)
        : throw new InvalidOperationException("此路不通");

    private static IReadOnlyDictionary<int, CampaignRegion> Load()
    {
        using var stream = typeof(CampaignRegion).Assembly.GetManifestResourceStream("Qhlc.World.regions.json")
            ?? throw new InvalidDataException("缺少剧情地图表");
        var rows = JsonSerializer.Deserialize<CampaignRegion[]>(stream);
        if (rows is not { Length: > 1 } || rows.Any(r => r.Id <= 0 || r.Speaker <= 0 || r.X <= 0 || r.Y <= 0 ||
            string.IsNullOrWhiteSpace(r.Name) || string.IsNullOrWhiteSpace(r.SpeakerName) ||
            r.Exit == r.Id || !rows.Any(other => other.Id == r.Exit && other.Exit == r.Id)) ||
            rows.DistinctBy(r => r.Id).Count() != rows.Length)
            throw new InvalidDataException("剧情区域或往返出口无效");
        return rows.ToDictionary(r => r.Id);
    }
}

/// <summary>地图事件的脚底像素坐标，不是格子序号。</summary>
public sealed record MapPoint(int X, int Y);
