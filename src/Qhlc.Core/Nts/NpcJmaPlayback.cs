namespace Qhlc.Core.Nts;

/// <summary>为 NPC 整图选择实际播放槽位。战斗缺槽回退阵营待机，地图缺槽回退最小可用站立槽。</summary>
public static class NpcJmaPlayback
{
    /// <summary>
    /// 解析战斗播放槽：请求槽有帧则用之，否则回退 <c>16+team</c> 阵营待机。
    /// 主调用方为后续战斗 NPC 视图；本任务只提供选择函数。
    /// </summary>
    /// <returns>解析到可用槽时为 true，并把实际槽写入 <paramref name="sequence"/>。</returns>
    public static bool ResolveBattleSequence(
        string assetsRoot, int npcBlockId, int requestedSeq, int team, out int sequence)
    {
        sequence = requestedSeq;
        if (NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, requestedSeq, out _))
            return true;
        sequence = 16 + team;
        return NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, sequence, out _);
    }

    /// <summary>
    /// 解析地图播放槽：请求槽有帧则用之，否则取 <c>8..15</c> 中最小且帧数大于 0 的站立槽。
    /// 主调用方为 <c>ActorAnimator</c> 在 <c>NpcBlockId&gt;0</c> 时取站立/行走帧。
    /// </summary>
    /// <returns>解析到可用槽时为 true，并把实际槽写入 <paramref name="sequence"/>。</returns>
    public static bool ResolveMapSequence(
        string assetsRoot, int npcBlockId, int requestedSeq, out int sequence)
    {
        sequence = requestedSeq;
        if (NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, requestedSeq, out _))
            return true;
        for (var stand = 8; stand <= 15; stand++)
        {
            if (!NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, stand, out _))
                continue;
            sequence = stand;
            return true;
        }
        return false;
    }
}
