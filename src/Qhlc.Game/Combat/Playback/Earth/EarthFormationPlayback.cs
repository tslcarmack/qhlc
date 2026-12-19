using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>跨排地裂按固定阵位布点，空位仍有特效。只移动身体，不改变结算目标。</summary>
internal abstract class EarthFormationPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected abstract double StaggerSeconds { get; }

    /// <summary>0x6c5c14 按取点者（受击方）的朝向投影，正数指向施法方，不能继续向后排外延。</summary>
    protected Vector2 Cell(int column, int distance, int row = 0) =>
        Cast.RankCenter(1 - Cast.Team, row) + (new Vector2(-60, 30) * (column - 2)
            - (Cast.Forward * distance).Round()) * Cast.Scale;

    protected override void Update()
    {
        // 0x625e36、0x669413：起裂时即切受击槽，不能等到扣血才开始反应。
        if (Elapsed < 0.8) return;
        if (Elapsed < HitAt)
        {
            foreach (var view in Cast.Views) view.PlayAction(BattlePose.Hurt, HitAt - Elapsed);
            return;
        }
        var elapsed = Elapsed - HitAt;
        var flight = (float)Math.Min(1, elapsed * 160 / 60);
        var recovery = Mathf.SmoothStep(0, 0.2f, (float)(FinishAt - Elapsed));
        foreach (var target in Cast.Views)
        {
            if (!WasHit(target)) continue;
            var back = BattleFormation.Cell(target.Slot).Row == 1;
            var axis = back ? Cast.Forward : -Cast.Forward;
            // 60 像素击退与倒地帧门限来自表现类；抛起和触地压缩按视觉反馈调校。
            var arc = Vector2.Up * (4 * 32 * flight * (1 - flight));
            target.SkillMotion.Position = (axis * (60 * flight) + arc) * recovery * Cast.Scale;
            var compression = Mathf.Max(0, 1 - Mathf.Abs((float)(elapsed - StaggerSeconds)) / 0.1f);
            target.SkillMotion.Scale = new Vector2(1 + 0.1f * compression, 1 - 0.27f * compression);
            if (elapsed < StaggerSeconds) target.PlayAction(BattlePose.Hurt, StaggerSeconds - elapsed);
            else target.Knockdown = recovery < 1 ? null : (axis.X > 0, elapsed - StaggerSeconds);
        }
    }

    internal override void Cleanup()
    {
        foreach (var target in Cast.Views) target.Knockdown = null;
        base.Cleanup();
    }
}
