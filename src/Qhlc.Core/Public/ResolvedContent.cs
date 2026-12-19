namespace Qhlc.Core.Public;

/// <summary>
/// 启动时选定的区域、参战角色、玩家身体块映射，以及敌方 001 整图块映射，交给地图会话工厂。
/// </summary>
/// <param name="AreaId">场景区域编号。</param>
/// <param name="SceneName">场景名称。</param>
/// <param name="AllyNpcIds">本场己方 NpcId 列表。</param>
/// <param name="EnemyNpcIds">本场敌方 NpcId 列表。</param>
/// <param name="NpcIdToBlockId">本场每个 NpcId 对应的可合成玩家身体块；当前仍为 2000。</param>
/// <param name="NpcIdToNpcBlockId">敌方 NpcId 到 001 族块 Id 的对照；己方 Id 不出现；无对照时为空字典。</param>
public sealed record ResolvedContent(
    int AreaId,
    string SceneName,
    IReadOnlyList<int> AllyNpcIds,
    IReadOnlyList<int> EnemyNpcIds,
    IReadOnlyDictionary<int, int> NpcIdToBlockId,
    IReadOnlyDictionary<int, int> NpcIdToNpcBlockId);
