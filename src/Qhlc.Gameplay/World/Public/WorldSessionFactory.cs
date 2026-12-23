using Qhlc.Core.Nts;
using Qhlc.Core.Public;
using Qhlc.Player.Public;

namespace Qhlc.World.Public;

/// <summary>首次进入区域时建立地图和队伍；从同一区域的战斗返回时复用原会话。</summary>
public sealed class WorldSessionFactory(Func<int, NtsMap> loadMap, Func<ResolvedContent, CharacterRoster> loadRoster)
{
    /// <summary>同区域直接复用会话，首次进入或切换区域才加载地图并创建队伍。</summary>
    public WorldSession Open(ResolvedContent content, WorldSession? previous = null, Party? campaignParty = null)
    {
        if (previous != null && previous.Content.AreaId == content.AreaId) return previous;

        var map = loadMap(content.AreaId);
        var spawn = PickPlayerSpawn(map);
        var positions = PickEnemyPositions(map, spawn, content.EnemyNpcIds.Count);
        var roster = loadRoster(content);
        var party = campaignParty ?? roster.CreateParty();
        party.Leader.FootX = spawn.X;
        party.Leader.FootY = spawn.Y;
        return new WorldSession(content, map, party.Leader, party, roster.CreateEnemies(positions));
    }

    /// <summary>从可行走网格中找最靠近地图中心的格子，返回脚底像素坐标。</summary>
    private static (int X, int Y) PickPlayerSpawn(NtsMap map)
    {
        var cells = new List<(int Gx, int Gy)>();
        foreach (var cell in EnumerateWalkableCells(map))
            cells.Add(cell);

        if (cells.Count == 0)
            return (Math.Max(0, map.ImgW / 2), Math.Max(0, map.ImgH / 2));

        var cx = (map.Gw - 1) / 2.0;
        var cy = (map.Gh - 1) / 2.0;
        var best = cells[0];
        var bestDist = double.MaxValue;
        foreach (var c in cells)
        {
            var d = (c.Gx - cx) * (c.Gx - cx) + (c.Gy - cy) * (c.Gy - cy);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }

        return CellFoot(best.Gx, best.Gy);
    }

    /// <summary>排除出生点附近的格子，再从候选位置中间隔取点。</summary>
    private static List<(int X, int Y)> PickEnemyPositions(NtsMap map, (int X, int Y) playerFoot, int count)
    {
        var result = new List<(int X, int Y)>(count);
        var candidates = new List<(int Gx, int Gy)>();
        foreach (var cell in EnumerateWalkableCells(map))
        {
            var foot = CellFoot(cell.Gx, cell.Gy);
            if (Manhattan(foot, playerFoot) < 12 * NtsMap.CellPixels)
                continue;
            candidates.Add(cell);
        }

        if (candidates.Count == 0)
            return result;

        var stride = Math.Max(1, candidates.Count / (count + 1));
        for (var i = 0; i < count && i * stride < candidates.Count; i++)
        {
            var c = candidates[i * stride];
            result.Add(CellFoot(c.Gx, c.Gy));
        }

        return result;
    }

    private static IEnumerable<(int Gx, int Gy)> EnumerateWalkableCells(NtsMap map)
    {
        for (var gx = 0; gx < map.Gw - 1; gx++)
        {
            for (var gy = 0; gy < map.Gh - 1; gy++)
            {
                if (map.Grid[gx * map.Gh + gy] == 0)
                    yield return (gx, gy);
            }
        }
    }

    private static (int X, int Y) CellFoot(int gx, int gy) =>
        (gx * NtsMap.CellPixels + NtsMap.CellPixels / 2, gy * NtsMap.CellPixels + NtsMap.CellPixels / 2);

    private static int Manhattan((int X, int Y) a, (int X, int Y) b) =>
        Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
}
