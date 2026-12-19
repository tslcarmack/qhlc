using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>将单次生命变化同步到目标血条。</summary>
internal sealed class HealthFeedback : IHitFeedback
{
    public void Play(BattleActorView target, BattleHit hit, int index) => target.ShowHealthChange(hit.Amount);
}
