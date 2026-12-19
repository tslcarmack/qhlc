using Godot;

namespace Qhlc.Game;

/// <summary>戰象衝鋒（10032）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>TWarElephant：领象出列挥击后两排战象冲阵，WA0089.wav 后接 WA0088.wav。NPC 31005 使用整图模型 1468。</remarks>
internal sealed class Skill10032(SkillContext cast, ChargeFrames cache) : ElephantChargePlayback(cast, cache, 1468)
{
    protected override double Schedule()
    {
        Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        var entry = Cast.RankCenter(Cast.Team, 1);
        var approach = Travel(entry, Cast.Caster);
        var leader = Track(entry, Cast.Caster, 0, approach);
        var attack = 0.35 + 0.2;
        Track(Cast.Caster, Cast.Caster, approach, attack, leader, true);
        var start = approach + attack;
        var end = Cast.Primary + Cast.Forward * 200 * Cast.Scale;
        Track(Cast.Caster, end, start, Travel(Cast.Caster, end), leader);
        // 0x6647e4..0x664cce：领象以外每排八个，第二排错位排列。
        var lanes = new Vector2[16];
        for (var i = 0; i < 8; i++)
        {
            lanes[i] = new Vector2(Left ? 300 : 10, Left ? 10 : -130) + new Vector2(-40, 20) * i;
            lanes[i + 8] = lanes[i] + (Left ? new Vector2(80, 40) : new Vector2(70, 30));
        }
        ReleaseSound = start;
        SecondSound = start + 0.35;
        PlayImpactSound = false;
        return Charge(Cast.RankCenter(Cast.Team, Cast.TargetRow), lanes, start, 1);
    }
}
