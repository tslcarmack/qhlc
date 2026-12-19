using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>将逻辑阵位换算为战场局部像素坐标，视口居中由控制器负责。</summary>
internal static class BattleLayout
{
    public const byte DefaultField = 101;
    public static readonly Vector2 Canvas = new(800, 600);
    /// <summary>战场局部坐标原点在背景图上的像素位置。</summary>
    public static readonly Vector2 Origin = new(400, 335);
    public static readonly Vector2 RowStep = new(60, 54);
    public static bool Crowded(int allies, int enemies) => Math.Max(allies, enemies) > 3;

    /// <summary>按阵位和本排实际人数计算居中站位，再按阵营镜像。</summary>
    public static Vector2 Home(BattleUnit unit, int count, bool crowded)
    {
        var (row, column) = BattleFormation.Cell(unit.Slot);
        var width = Math.Min(BattleFormation.Columns, count - row * BattleFormation.Columns);
        var lane = column - (width - 1) * 0.5f;
        var side = unit.Team == 0 ? 1 : -1;
        var rank = crowded ? new Vector2(136, 52) + RowStep * row : new Vector2(145, 61);
        var spacing = crowded ? new Vector2(-60, 30) : new Vector2(-89, 47);
        return side * rank + lane * spacing;
    }
}
