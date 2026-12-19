using Godot;

namespace Qhlc.Game;

/// <summary>湧泉（11005）：跃近单个敌人，从脚下喷出水柱，目标被顶起后左右翻倒、落回原位。</summary>
/// <remarks>
/// TFountain：抵达时命中一次，L10046 与 WB0011.wav 同步。上升速度沿用项目默认值，
/// 倒地槽按横摆方向切换，具体切帧时刻未逐帧核实。
/// </remarks>
internal sealed class Skill11005(SkillContext cast) : LeapStrikePlayback(cast)
{
    // TFountain 0x62c1ff..0x62c438：位移单位为战场像素，时间单位为秒。
    private const float Height = 118;
    private const float Swing = 20;
    private const double RiseSeconds = Height / 360.0;
    private const double LegSeconds = Swing / 120.0;
    private const double FallSeconds = Height / 720.0;
    private double _fallAt;

    protected override double ScheduleStrike(double hit)
    {
        var waterEnd = hit + Emit(Cast.Strip(10046), Cast.Primary, hit);
        var returnAt = hit + RiseSeconds + 4 * LegSeconds;
        _fallAt = Math.Max(returnAt, waterEnd);
        FinishAt = _fallAt + FallSeconds;
        return returnAt;
    }

    protected override void Update()
    {
        base.Update();
        if (Elapsed < HitAt || Cast.Views.Count == 0) return;
        var target = Cast.Views[0];
        var sinceHit = Elapsed - HitAt;
        if (sinceHit < RiseSeconds)
        {
            target.PlayAction(BattlePose.Hurt, RiseSeconds - sinceHit);
            target.SkillMotion.Position = Vector2.Up * Height * (float)(sinceHit / RiseSeconds) * Cast.Scale;
            return;
        }

        // 水柱不跟着人物走。四段相对位移 +20、-20、-20、+20，按绝对时间采样避免掉帧漂移。
        var airborne = sinceHit - RiseSeconds;
        var leg = (float)Math.Min(airborne / LegSeconds, 4);
        var x = Swing * (leg < 1 ? leg : leg < 3 ? 2 - leg : leg - 4);
        var descent = (float)Math.Clamp((Elapsed - _fallAt) / FallSeconds, 0, 1);
        target.SkillMotion.Position = new Vector2(x, -Height * (1 - descent)) * Cast.Scale;
        // 退水后按受击方的朝向落地，保持末帧至回跳结束。
        target.Knockdown = (leg >= 4 ? Cast.Team == 0 : leg < 1 || leg >= 3, airborne);
    }

    internal override void Cleanup()
    {
        if (Cast.Views.Count > 0) Cast.Views[0].Knockdown = null;
        base.Cleanup();
    }
}
