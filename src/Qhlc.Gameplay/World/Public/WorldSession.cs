using Qhlc.Core.Nts;
using Qhlc.Core.Public;
using Qhlc.Player.Public;

namespace Qhlc.World.Public;

/// <summary>保存地图碰撞、队伍和遇敌状态。离开地图进入战斗时，场景可销毁，会话继续存在。</summary>
public sealed class WorldSession
{
    public const int EnemyHitboxPixels = NtsMap.CellPixels;

    public ResolvedContent Content { get; }
    public NtsMap Map { get; }
    public PlayerCharacter Player { get; }
    public Party Party { get; }
    public IReadOnlyList<NpcCharacter> MapNpcs { get; }

    /// <summary>Player foot X; mirrors <see cref="Player"/>.</summary>
    public int PlayerX
    {
        get => Player.FootX;
        set => Player.FootX = value;
    }

    /// <summary>Player foot Y; mirrors <see cref="Player"/>.</summary>
    public int PlayerY
    {
        get => Player.FootY;
        set => Player.FootY = value;
    }

    /// <summary>Map enemy foot positions; mirrors <see cref="MapNpcs"/>.</summary>
    public IReadOnlyList<(int X, int Y)> EnemyPositions { get; }

    // 战后仍与敌人重叠时禁止再次触发；离开所有敌人碰撞框后解除。
    private bool _encounterConsumed;

    public WorldSession(
        ResolvedContent content,
        NtsMap map,
        PlayerCharacter player,
        Party party,
        IReadOnlyList<NpcCharacter> mapNpcs)
    {
        Content = content ?? throw new ArgumentNullException(nameof(content));
        Map = map ?? throw new ArgumentNullException(nameof(map));
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Party = party ?? throw new ArgumentNullException(nameof(party));
        MapNpcs = mapNpcs ?? throw new ArgumentNullException(nameof(mapNpcs));
        EnemyPositions = mapNpcs.Select(n => (n.FootX, n.FootY)).ToList();
    }

    /// <summary>Player-centered AABB vs map NPC foot hitboxes (20×20 px).</summary>
    public bool TryEncounter()
    {
        var half = EnemyHitboxPixels / 2;
        return TryEncounter((Player.FootX - half, Player.FootY - half, EnemyHitboxPixels, EnemyHitboxPixels));
    }

    /// <param name="playerRect">Player AABB in map pixels (x, y, width, height).</param>
    public bool TryEncounter((int X, int Y, int W, int H) playerRect)
    {
        foreach (var npc in MapNpcs)
        {
            if (RectsOverlap(
                    playerRect.X,
                    playerRect.Y,
                    playerRect.W,
                    playerRect.H,
                    npc.FootX,
                    npc.FootY,
                    EnemyHitboxPixels,
                    EnemyHitboxPixels))
                return !_encounterConsumed;
        }

        // Rearm only after walking away from the encounter that just ended.
        _encounterConsumed = false;
        return false;
    }

    /// <summary>战斗结束时调用，防止恢复地图的首帧再次进入战斗。</summary>
    public void MarkEncounterConsumed() => _encounterConsumed = true;

    private static bool RectsOverlap(
        int ax,
        int ay,
        int aw,
        int ah,
        int bx,
        int by,
        int bw,
        int bh)
    {
        return ax < bx + bw && ax + aw > bx && ay < by + bh && ay + ah > by;
    }
}
