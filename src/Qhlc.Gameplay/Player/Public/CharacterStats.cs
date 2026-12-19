namespace Qhlc.Player.Public;

/// <summary>角色属性值，分别作为基础数值和计算装备加成后的结果。</summary>
public readonly record struct CharacterStats(
    int MaxHp, int Hp, int MaxSp, int Sp, int Atk, int Def, int Intel, int Agi, int Element);
