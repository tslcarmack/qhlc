namespace Qhlc.Core.Public;

/// <summary>人物表记录。角色创建时读取基础属性与模型号，不在表记录上扣血。</summary>
public readonly record struct NpcRecord(
    int Id,
    string Name,
    int ModelId,
    int Level,
    int Hp,
    int Sp,
    int Atk,
    int Def,
    int Int,
    int Agi,
    int Faction);
