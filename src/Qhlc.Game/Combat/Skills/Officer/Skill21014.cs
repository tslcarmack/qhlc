using Godot;

namespace Qhlc.Game;

/// <summary>天火鎌斬（21014）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 四点蓄火后镰刃飞出，落地倒放火轮，交替叠加两组斩击。
/// 对照 TFireSickle。声音调用：WA0059.WAV、WB0005.WAV。
/// </remarks>
internal sealed class Skill21014(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        for (var i = 0; i < 4; i++)
            Emit(Layer(10585), Cast.Caster + Vector2.Up.Rotated(i * Mathf.Pi / 2) * 46 * Cast.Scale, 0, 1);
        ReleaseSound = 1;
        var hit = Volley(1, 10440);
        Each(hit, 10584, 10408);
        Each(hit + 0.08, 10294, 10583);
        Each(hit + 0.28, 10582, 10295);
        RepeatedSounds.Add(hit + 0.48);
        React(hit, 0.7, Cast.Forward * 32, 16, true);
        return hit;
    }
}
