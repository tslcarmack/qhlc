using Qhlc.Inventory.Public;

namespace Qhlc.Combat.Public;

/// <summary>行囊指令展示用的当前库存与实际恢复预览，不能代替结算时的检查。</summary>
public sealed record BattleMedicine(int Id, string Name, int Count, Recovery Preview);
