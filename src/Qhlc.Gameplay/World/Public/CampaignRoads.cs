using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.World.Public;

/// <summary>一局旅程共享的有向路网。只接受本章开放的跨图指令，不补反向边或推测条件。</summary>
public sealed class CampaignRoads
{
    private readonly Dictionary<int, IReadOnlyList<EveWarpRoute>> _routes = new();

    /// <summary>按脚本取目标键后才筛选开放图，未开放的备选项也不能被误判为无条件分支。</summary>
    public CampaignRoads(EveArchive archive, IEnumerable<SceneRecord>? scenes = null)
    {
        var labels = (scenes ?? NtsTemplates.Default.Scenes).ToDictionary(r => (r.AreaId, (int)r.Seq), r => r.Name);
        var open = CampaignRegion.All.Select(r => r.Id).ToHashSet();
        foreach (var region in CampaignRegion.All)
        {
            var map = archive.Read(region.Id);
            var routes = new List<EveWarpRoute>();
            var choices = region.BranchKeys?.ToDictionary() ?? [];
            foreach (var gate in map.Triggers)
            {
                var targets = map.Warps(gate).Select(w => w.Target).DistinctBy(d => d.Key).ToArray();
                EveDestination target;
                if (choices.Remove(gate.Id, out var key))
                {
                    target = targets.SingleOrDefault(t => t.Key == key)
                        ?? throw new InvalidDataException($"{region.Id} 路口 {gate.Id} 没有目标键 {key}");
                }
                else if (targets.Length == 1) target = targets[0];
                else continue;

                if (target.MapA != target.MapB || target.MapA == region.Id || !open.Contains(target.MapA)) continue;
                if (target.Column is < 1 or > int.MaxValue / NtsMap.CellPixels ||
                    target.Row is < 1 or > int.MaxValue / NtsMap.CellPixels || target.Facing is < 0 or > 7)
                    throw new InvalidDataException($"{region.Id} 路口 {gate.Id} 目标坐标或朝向无效");
                // 目的键不是触发区编号；原表无名的路口仍以事件为准。
                var label = labels.GetValueOrDefault((region.Id, target.Key));
                routes.Add(new(gate, target, string.IsNullOrWhiteSpace(label) ? CampaignRegion.Get(target.MapA).Name : label));
            }
            if (choices.Count != 0 || routes.Count == 0) throw new InvalidDataException($"{region.Id} 开放路口配置无效");
            _routes.Add(region.Id, routes.AsReadOnly());
        }
    }

    /// <summary>进入地图后，从触发区内挑选可行走的路标点击目标，不改变实际触发范围。</summary>
    public IReadOnlyList<RoadGate> Bind(int areaId, NtsMap map)
    {
        var roads = new List<RoadGate>();
        foreach (var route in _routes[areaId])
        {
            var gate = route.Trigger;
            if (gate.Column < 1 || gate.Row < 1 || gate.Width < 1 || gate.Height < 1 ||
                (long)gate.Column + gate.Width > map.Gw || (long)gate.Row + gate.Height > map.Gh)
                throw new InvalidDataException($"{areaId} 路口 {gate.Id} 越界");
            var cells = from row in Enumerable.Range(gate.Row - 1, gate.Height)
                        from column in Enumerable.Range(gate.Column - 1, gate.Width)
                        where map.IsCellWalkable(column, row)
                        let center = NtsMap.CellCenter(column, row)
                        select new MapPoint(center.X, center.Y);
            var point = gate.MarkerX > 0 && gate.MarkerY > 0
                ? cells.MinBy(p => Math.Abs(p.X - gate.MarkerX) + Math.Abs(p.Y - gate.MarkerY))
                : cells.FirstOrDefault();
            if (point == null) throw new InvalidDataException($"{areaId} 路口 {gate.Id} 无法通行");
            var dest = route.Target;
            var entry = NtsMap.CellCenter(dest.Column - 1, dest.Row - 1);
            roads.Add(new(gate, point, dest.MapA, new(entry.X, entry.Y), dest.Facing, dest.Key, route.Label));
        }
        return roads.AsReadOnly();
    }

    private sealed record EveWarpRoute(EveTrigger Trigger, EveDestination Target, string Label);
}

/// <summary>本图路口的寻路终点与对图脚底落点均为像素；真正的触发范围由原事件矩形决定。</summary>
public sealed record RoadGate(EveTrigger Trigger, MapPoint Sign, int Destination, MapPoint Arrival, int Facing,
    int DestinationKey, string Label)
{
    /// <summary>按脚底从一基矩形的左上角起算，右侧及下侧边界不计入。</summary>
    public bool Contains(MapPoint foot)
    {
        if (foot.X < 0 || foot.Y < 0) return false;
        var (x, y) = NtsMap.PixelToCell(foot.X, foot.Y);
        return x >= Trigger.Column - 1 && x < Trigger.Column - 1 + Trigger.Width &&
            y >= Trigger.Row - 1 && y < Trigger.Row - 1 + Trigger.Height;
    }
}
