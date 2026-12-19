using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>受击反馈组件。读取已结算的命中记录，只改变表现。</summary>
internal interface IHitFeedback
{
    void Play(BattleActorView target, BattleHit hit, int index);
}

/// <summary>按目标整理即时与回合末的命中记录，依次通知血条、身体反应和飘字组件。</summary>
internal sealed class HitPresenter(params IHitFeedback[] components)
{
    private const double HitInterval = 0.12;

    /// <summary>同一目标的命中按顺序错开，多个目标并行播放。返回最长的反馈延迟秒数。</summary>
    public double Present(BattleStep step, IReadOnlyDictionary<int, BattleActorView> views)
    {
        var duration = 0.0;
        foreach (var group in step.Hits.Concat(step.RoundEndHits).GroupBy(hit => hit.Target))
        {
            if (!views.TryGetValue(group.Key, out var view)) continue;
            var hits = group.ToArray();
            var timeline = view.CreateTween();
            for (var i = 0; i < hits.Length; i++)
            {
                var index = i;
                if (i > 0) timeline.TweenInterval(HitInterval);
                timeline.TweenCallback(Callable.From(() =>
                {
                    foreach (var component in components) component.Play(view, hits[index], index);
                }));
            }
            duration = Math.Max(duration, (hits.Length - 1) * HitInterval);
        }
        return duration;
    }
}
