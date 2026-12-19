using Godot;

namespace Qhlc.Game;

/// <summary>聖靈暴衝（14053）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 四系法阵在目标周围合拢并闪光，随后四个光点同时绕目标转过四段，完成一圈后结算一次伤害。
/// 原表现类：TCrazySoul。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14053(SkillContext cast) : SkillPlayback(cast)
{
    protected override double Schedule()
    {
        Vector2 Point(int x, int y) => Cast.Primary + new Vector2(x, y) * Cast.Scale;
        var seals = new[]
        {
            (Cast.Strip(10077), Point(10, 0), Point(10, 80), 10),
            (Cast.Strip(10078), Point(-80, 80), Point(0, 80), 10),
            (Cast.Strip(10080), Point(80, 80), Point(0, 80), 10),
            (Cast.Strip(10070), Point(0, 130), Point(0, 50), 16)
        };
        // The opening and moving seals use the same four slots in the same tick.
        var merge = 0.0;
        foreach (var (strip, from, to, _) in seals)
            merge = Math.Max(merge, Fly(strip with { Mode = 3, PixelsPerMs = 0.25 }, from, to, 0));
        foreach (var (strip, _, to, first) in seals)
            Emit(strip with { Mode = 2, First = first }, to, merge);
        Emit(Cast.Strip(10170), Point(0, 80), merge);

        Vector2[] ring = [Point(-80, 0), Point(0, -30), Point(80, 0), Point(0, 30)];
        int[] sprites = [10049, 10050, 10051, 10066];
        var start = merge + 0.8;
        for (var leg = 0; leg < ring.Length; leg++)
        {
            var arrival = start;
            for (var i = 0; i < sprites.Length; i++)
            {
                var index = (i + leg) % ring.Length;
                arrival = Math.Max(arrival, Fly(Cast.Strip(sprites[i]), ring[index], ring[(index + 1) % ring.Length], start));
            }
            start = arrival;
        }
        return start;
    }
}
