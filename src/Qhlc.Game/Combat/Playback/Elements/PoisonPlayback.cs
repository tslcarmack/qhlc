using Godot;

namespace Qhlc.Game;

/// <summary>施毒的目标图层，持续扣血由回合规则处理。</summary>
internal class PoisonPlayback(SkillContext cast) : ElementPlayback(cast)
{
    protected override double Release(Vector2 target, double start)
    {
        var poison = Cast.Strip(10049);
        for (var i = 0; i < 10; i++)
            Emit(poison with
            {
                X = Random.Shared.Next(-25, 25),
                Y = -Random.Shared.Next(100),
                Interval = poison.Interval + Random.Shared.Next(100)
            }, target, start, 0.8);
        return start;
    }
}
