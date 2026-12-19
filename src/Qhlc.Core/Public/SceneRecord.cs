namespace Qhlc.Core.Public;

/// <summary>场景表中的区域信息，供启动时选择地图。</summary>
public readonly record struct SceneRecord(int AreaId, byte Seq, byte MapSet, string Name);
