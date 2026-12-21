using Godot;

namespace Qhlc.Game;

/// <summary>按阵营选取箭矢第三帧，连续发射三轮，各轮到达时播放独立声音。</summary>
internal abstract class TowerVolleyPlayback(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        var flight = Cast.Player.FlightTime(Cast.Caster, Cast.Primary, Layer(Face(10073, 10072)).PixelsPerMs);
        var hit = 0.18 + flight;
        for (var wave = 0; wave < 3; wave++)
        {
            var launch = 0.18 + wave * 0.16;
            var arrow = Layer(Face(10073, 10072)) with { First = 3, Last = 3, Mode = 4 };
            foreach (var target in Cast.Targets)
                Cast.Player.AddParticle(arrow, target, launch, Cast.Caster, flight, scale: Cast.Scale);
            if (wave > 0) ImpactSounds.Add(launch + flight);
        }
        React(hit, 0.46, Cast.Forward * 16, 6);
        return hit;
    }
}
