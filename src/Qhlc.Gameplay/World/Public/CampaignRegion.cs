using System.Text.Json;
using System.Text.Json.Serialization;

namespace Qhlc.World.Public;

/// <summary>剧情开放表。只覆盖驻点、城镇归属和条件选路，所有出口及落点由事件包提供。</summary>
public sealed record CampaignRegion(int Id, string Name, IReadOnlyList<Resident> Residents,
    MapPoint? Chest, MapPoint? Start, int? ServiceArea, IReadOnlyDictionary<int, int>? BranchKeys)
{
    private static readonly IReadOnlyDictionary<int, CampaignRegion> Regions = Load();

    /// <summary>新建、跨区和续玩统一从白名单取区域，不让档案直接指定资源路径。</summary>
    public static CampaignRegion Get(int id) => Regions.TryGetValue(id, out var region)
        ? region : throw new InvalidDataException($"未知剧情区域 {id}");

    /// <summary>行记使用本区剧情人物的称呼，不从商贩名单推断。</summary>
    [JsonIgnore]
    public string SpeakerName => Residents.Single(r => r.Role == ResidentRole.Story).Name;

    /// <summary>共用剧情和城镇服务时使用的地区号；存档仍写物理地图 Id。</summary>
    [JsonIgnore]
    public int District => ServiceArea ?? Id;

    /// <summary>供路网构建时筛选本章开放的地图。</summary>
    public static IEnumerable<CampaignRegion> All => Regions.Values;

    /// <summary>整张地图的事件点，供组装会话时逐一校验。</summary>
    [JsonIgnore]
    public IEnumerable<MapPoint> Points => Residents.Select(r => r.Point)
        .Concat(Chest is null ? [] : [Chest]).Concat(Start is null ? [] : [Start]);

    private static IReadOnlyDictionary<int, CampaignRegion> Load()
    {
        using var stream = typeof(CampaignRegion).Assembly.GetManifestResourceStream("Qhlc.World.regions.json")
            ?? throw new InvalidDataException("缺少剧情地图表");
        var rows = JsonSerializer.Deserialize<CampaignRegion[]>(stream);
        if (rows is not { Length: > 1 } || rows.Any(r => r.Id <= 0 || string.IsNullOrWhiteSpace(r.Name) ||
            r.Residents == null || r.Residents.DistinctBy(n => n.Role).Count() != r.Residents.Count ||
            r.Residents.Any(n => !Enum.IsDefined(n.Role) || n.Id <= 0 || string.IsNullOrWhiteSpace(n.Name) ||
                n.Role is ResidentRole.Office or ResidentRole.Trade or ResidentRole.Inn && (string.IsNullOrWhiteSpace(n.Greeting) || string.IsNullOrWhiteSpace(n.Offer))) ||
            r.Points.Any(p => p is not { X: > 0, Y: > 0 }) ||
            r.ServiceArea is int district && (!rows.Any(other => other.Id == district && other.ServiceArea == null && other.Residents.Count > 0 &&
                !other.Residents.Select(n => n.Role).Intersect(r.Residents.Select(n => n.Role)).Any()))) ||
            rows.DistinctBy(r => r.Id).Count() != rows.Length)
            throw new InvalidDataException("剧情区域或服务归属无效");
        return rows.ToDictionary(r => r.Id, r => r with
        {
            Residents = Array.AsReadOnly(r.ServiceArea == null ? r.Residents.ToArray() :
                rows.Single(a => a.Id == r.District).Residents.Concat(r.Residents).ToArray()),
            BranchKeys = r.BranchKeys == null ? null : r.BranchKeys.ToDictionary().AsReadOnly()
        });
    }
}

/// <summary>地图事件的脚底像素坐标，不是格子序号。</summary>
public record MapPoint(int X, int Y)
{
    /// <summary>地图交互的近身范围，以脚底为中心，单位像素。</summary>
    public bool InReach(MapPoint foot) => Within(foot, 68);

    private bool Within(MapPoint other, int radius)
    {
        var dx = (double)X - other.X;
        var dy = (double)Y - other.Y;
        return dx * dx + dy * dy <= radius * radius;
    }
}

/// <summary>固定人物的表号、站位和招呼语。剧情人物由任务进度生成台词。</summary>
public sealed record Resident(ResidentRole Role, int Id, string Name, MapPoint Point, string Greeting = "", string Offer = "");

/// <summary>一次对话只可进入当前人物提供的服务。</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ResidentRole>))]
public enum ResidentRole { Story, Office, Trade, Inn, Xun, Child }
