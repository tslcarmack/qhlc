using Godot;

namespace Qhlc.Game;

/// <summary>驅象突（10023）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>TElephantsCrush：九象按三排冲阵，入场和越线各响一次 WA0061.WAV。NPC 31001 使用整图模型 1364。</remarks>
internal sealed class Skill10023(SkillContext cast, ChargeFrames cache) : ElephantChargePlayback(cast, cache, 1364)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        ReleaseSound = 0.8;
        // 0x65358d..0x65384b：两阵营的第 3、7 号位置不同。
        Vector2[] lanes = [new(200, 30), new(100, -30), Left ? new(300, 90) : new(0, -90),
            new(200, 100), new(100, 40), new(0, -20), Left ? new(200, 160) : new(-100, -20), new(100, 100), new(0, 40)];
        var origin = Cast.Primary + (Cast.RankCenter(Cast.Team, Cast.TargetRow)
            - Cast.RankCenter(1 - Cast.Team, Cast.TargetRow));
        return Charge(origin, lanes, ReleaseSound.Value, 2);
    }
}
