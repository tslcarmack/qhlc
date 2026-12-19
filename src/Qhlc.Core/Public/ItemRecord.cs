namespace Qhlc.Core.Public;

/// <summary>物品表原始字段，供装备目录解析属性、图标和外观。</summary>
public readonly record struct ItemRecord(
    int Id,
    string Name,
    int Category,
    int EquipSlot,
    int Effect1Code,
    int Effect1Value,
    int Effect2Code,
    int Effect2Value,
    int IconGroup,
    int IconId,
    int Pack1,
    int Pack2,
    int Pack3,
    int Pack4,
    int Pack5,
    int Pack6,
    int Pack7,
    int Pack8);
