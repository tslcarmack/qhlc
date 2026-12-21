using Godot;

namespace Qhlc.Game;

/// <summary>法阵一秒后展开召唤层，第三帧引爆，四路碎片从受击区域向外飞散。</summary>
internal abstract class EruptionPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var layers = Cast.Program.Spawns;
        Emit(layers[0], Cast.Caster, 0);
        ImpactSounds.Add(1);
        Emit(layers[1], Cast.Caster, 1);
        Emit(layers[2], Cast.Caster, 1);
        for (var i = 3; i <= 5; i++) Emit(layers[i], Center, 1);
        var hit = 1 + 3 * layers[5].Interval / 1000.0;
        FollowSound = hit;
        Emit(layers[6], Center, hit);
        Emit(layers[7], Center, hit);
        for (var i = 0; i < 4; i++)
        {
            var end = Center + Vector2.Right.Rotated(Mathf.Pi * (0.25f + i * 0.5f)) * 210 * Cast.Scale;
            Fly(layers[8], Center, end, hit);
        }
        React(hit, 0.82, Cast.Forward * 42, 60, true);
        FinishAt = hit + 2;
        return hit;
    }
}
