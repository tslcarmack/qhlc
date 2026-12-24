namespace Qhlc.Core.Public;

/// <summary>物品表原始字段。RestrictionFlags 是 +93 限制位，图标只用 +24 IconId。</summary>
public readonly record struct ItemRecord(
    int Id,
    string Name,
    int Category,
    int EquipSlot,
    int Effect1Code,
    int Effect1Value,
    int Effect2Code,
    int Effect2Value,
    int RestrictionFlags,
    int IconId,
    int Pack1,
    int Pack2,
    int Pack3,
    int Pack4,
    int Pack5,
    int Pack6,
    int Pack7,
    int Pack8)
{
    /// <summary>+26 备选图号，仅保留原值，不替代主图标。</summary>
    public int AlternateIconId { get; init; }
    /// <summary>+28 第一外观或变身</summary>
    public int AppearanceA { get; init; }
    /// <summary>+30 第二外观。</summary>
    public int AppearanceB { get; init; }
    /// <summary>+36 第一效果的专用限制。</summary>
    public int Effect1Limit { get; init; }
    /// <summary>+37 第二效果的专用限制。</summary>
    public int Effect2Limit { get; init; }
    /// <summary>+46 材料类型。</summary>
    public int MaterialType { get; init; }
    /// <summary>+47 材料或修补参数。</summary>
    public int MaterialValue { get; init; }
    /// <summary>+49 使用分支，普通恢复药为零。</summary>
    public int UseAction { get; init; }
    /// <summary>+82 合成限制。</summary>
    public bool SynthesisBlock { get; init; }
    /// <summary>+83 等级要求。</summary>
    public int MinLevel { get; init; }
    /// <summary>+84 玩家买入基价，零不出售。</summary>
    public int BuyPrice { get; init; }
    /// <summary>+88 玩家卖出基价。</summary>
    public int SellPrice { get; init; }
    /// <summary>+92 性别限制。</summary>
    public int SexRestriction { get; init; }
    /// <summary>+94 状态等按行为解释的参数。</summary>
    public int ParamA { get; init; }
    /// <summary>+98 物品属性原码。</summary>
    public int Element { get; init; }
    /// <summary>+99 场次等按行为解释的参数。</summary>
    public int ParamB { get; init; }
    /// <summary>+103 符咒取技能编号，其他类按行为区分。</summary>
    public int SkillOrParam { get; init; }
    /// <summary>+105 转生门槛。</summary>
    public int MinRebirth { get; init; }
    /// <summary>+106 战役兑换点数。</summary>
    public int BattlePointCost { get; init; }
    /// <summary>+108 船型位。</summary>
    public int ShipSizeBit { get; init; }
    /// <summary>+109 马鞍、画像、船具等专用参数。</summary>
    public int ContextRef { get; init; }
    /// <summary>+111 快递、战斗等限制位。</summary>
    public int ExtraFlags { get; init; }
    /// <summary>+112 套装编号。</summary>
    public int SetId { get; init; }
    /// <summary>+114 瘴疠参数，单位未证。</summary>
    public int MiasmaParam { get; init; }
    /// <summary>按 +115 声明长度读取的原文；非法文本不跨槽补读。</summary>
    public string Description { get; init; } = string.Empty;
}
