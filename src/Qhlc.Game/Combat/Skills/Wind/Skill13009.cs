using Godot;

namespace Qhlc.Game;

/// <summary>風捲殘雲（13009）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 先送出风团，抵达后展开风柱，第三帧叠加地面冲击。
/// 对照 TPlantGarlic。声音调用：WA0059.WAV、WB0011.WAV。
/// </remarks>
internal sealed class Skill13009(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        ReleaseSound = 0;
        var hit = Volley(0, 10017);
        Each(hit, 10016);
        Each(hit + 0.09, 10010);
        React(hit, 0.6, Cast.Forward * 34, 52, true);
        return hit;
    }
}
