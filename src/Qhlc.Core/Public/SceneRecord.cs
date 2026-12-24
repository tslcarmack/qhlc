namespace Qhlc.Core.Public;

/// <summary>当前地图及其事件目的键对应的出口名。NameByteLength 是 Big5 字节数。</summary>
public readonly record struct SceneRecord(int AreaId, byte Seq, byte NameByteLength, string Name);
