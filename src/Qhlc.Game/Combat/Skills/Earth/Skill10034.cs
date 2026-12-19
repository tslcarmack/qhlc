using Godot;

namespace Qhlc.Game;

/// <summary>黑屠岩王殺（10034）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>TGiantSnake 0x6693cb..0x66a18d：WA0065.wav 起裂，第五帧破土，30 毫秒后六层合击并响 WA0066.wav。</remarks>
internal sealed class Skill10034(SkillContext cast) : EarthFormationPlayback(cast)
{
    protected override double StaggerSeconds => 0.4;

    // 两个朝向分别使用独立的图层偏移，按每列先后绘制。
    private static readonly (int Sprite, int X, int Y, int OppositeX, int OppositeY)[] Layers =
    [
        (10498, -100, -10, -30, 10), (10494, -100, 0, -30, 80),
        (10493, -100, 0, -30, 80), (10496, -50, 0, -20, 70),
        (10497, -80, 0, 20, 80), (10495, -80, -30, 0, 50)
    ];

    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        ReleaseSound = 0.8;
        var crack = Cast.Strip(10171);
        var burst = ReleaseSound.Value + 5 * crack.Interval / 1000.0;
        var hit = burst + 0.03;
        var left = Cast.Team == 0;
        for (var i = 0; i < 3; i++)
        {
            var offset = i switch { 0 => -10, 1 => -40, _ => -30 };
            Emit(crack, Cell(i * 2, offset), ReleaseSound.Value);
            var point = Cell(i * 2, 30);
            Emit(Cast.Strip(10503) with { X = left ? -40 : 30, Y = left ? -30 : 30 }, point, burst);
            Emit(Cast.Strip(10504) with { X = left ? -30 : 0, Bottom = left ? 30 : 50 }, point, burst);
            Emit(Cast.Strip(10016) with { X = left ? -30 : i == 1 ? 0 : 30, Bottom = left ? 30 : 65 }, point, burst);
            foreach (var layer in Layers.AsSpan(i * 2, 2))
                Emit(Cast.Strip(layer.Sprite) with { X = left ? layer.X : layer.OppositeX, Y = left ? layer.Y : layer.OppositeY }, point, hit);
        }
        FinishAt = hit + StaggerSeconds + 2;
        return hit;
    }
}
