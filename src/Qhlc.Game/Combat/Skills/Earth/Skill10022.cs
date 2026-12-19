using Godot;

namespace Qhlc.Game;

/// <summary>地動破（10022）：敌方单体，造成伤害。</summary>
/// <remarks>TEarthShock 0x6529c9..0x652fd9：WB0020.WAV 起震，三次 WB0009.WAV 与碎石同步，末段叠加冲击。</remarks>
internal sealed class Skill10022(SkillContext cast) : ElementPlayback(cast, 500, 6)
{
    protected override double Release(Vector2 target, double start)
    {
        Emit(Cast.Strip(10259), target, start);
        // 四组各两层，末组回到第 1、2 个高度。碎石的随机范围取自两条抛射分支。
        for (var group = 0; group < 4; group++)
        {
            var at = start + group * 0.5;
            var x = group switch { 0 => 0, 2 => 10, _ => -10 };
            if (group > 0) FollowSounds.Add(at);
            React(at, group == 3 ? 0.8 : 0.45, Cast.Forward * (group == 3 ? 38 : 15) + Vector2.Right * x,
                group == 3 ? 54 : 20 + group * 10, fall: group == 3);
            for (var i = 0; i < 2; i++)
            {
                var level = (group == 3 ? 1 : group * 2) + i;
                Emit(Cast.Strip(10250) with { X = x, Y = -30 * level }, target, at);
                if (group == 0) continue;
                Scatter(10011, 1, group == 3);
                Scatter(10063, -1, group != 2);
            }

            void Scatter(int sprite, int side, bool down)
            {
                var rng = Random.Shared;
                var from = new Vector2(side * rng.Next(30), rng.Next(20));
                var to = new Vector2(side * rng.Next(50), down ? rng.Next(80) : -rng.Next(200));
                Fly(Cast.Strip(sprite), target + from * Cast.Scale, target + to * Cast.Scale, at);
            }
        }
        Emit(Cast.Strip(10304), target, start + 1.5);
        return start;
    }
}
