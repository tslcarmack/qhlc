namespace Qhlc.Core.Public;

/// <summary>启动时选定的区域、参战角色和外观块映射，交给地图会话工厂。</summary>
public sealed record ResolvedContent(
    int AreaId,
    string SceneName,
    IReadOnlyList<int> AllyNpcIds,
    IReadOnlyList<int> EnemyNpcIds,
    IReadOnlyDictionary<int, int> NpcIdToBlockId);
