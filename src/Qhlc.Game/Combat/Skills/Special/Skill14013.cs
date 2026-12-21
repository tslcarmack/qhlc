using Godot;

namespace Qhlc.Game;

/// <summary>鼓舞（14013）：友方单体，为目标施加强化状态。</summary>
/// <remarks>
/// 起阵后发出鼓舞光束，各受益者在抵达时同时叠加两层光环。
/// 对照 TInspire。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill14013(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10079);
        Show(Cast.Caster, 0.8, 10122);
        var hit = Volley(0.8, 10123);
        Each(hit, 10144, 10022);
        return hit;
    }
}
