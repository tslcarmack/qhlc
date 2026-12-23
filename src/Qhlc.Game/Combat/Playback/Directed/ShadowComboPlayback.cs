using Godot;

namespace Qhlc.Game;

/// <summary>幻影连击的分身轨迹及连续打击表现。</summary>
internal class ShadowComboPlayback(SkillContext cast) : SkillPlayback(cast)
{
    internal const double Beat = 0.5;
    private int _lastBeat = -1;

    protected override double Schedule()
    {
        ReleaseSound = 0;
        PlayImpactSound = false;
        var hit = Cast.StrikeSeconds;
        void StrikeLayer(int id, int bottom, double at, int spread = 0)
        {
            Emit(Cast.Strip(id) with
            {
                Bottom = bottom,
                X = Random.Shared.Next(30),
                Y = spread == 0 ? 0 : -Random.Shared.Next(spread)
            }, Cast.Primary, at);
        }
        StrikeLayer(10301, 220, hit, 40);
        // The second slash uses a 349px cell. Keep its bright centre at torso
        // height rather than treating the raw 0x578 argument as a world offset.
        StrikeLayer(10302, 140, hit, 60);
        StrikeLayer(10301, 180, hit + Beat);
        StrikeLayer(10303, 0, hit + Beat);
        StrikeLayer(10302, 80, hit + 2 * Beat);
        StrikeLayer(10303, 0, hit + 2 * Beat);
        FollowSounds.AddRange([hit, hit + Beat, hit + 2 * Beat]);
        FinishAt = hit + 3 * Beat;
        return hit;
    }

    internal static Vector2 PositionAt(Vector2 caster, Vector2 target, int team, float scale,
        double elapsed, double hit)
    {
        var side = (new Vector2(1, 0.5188f).Normalized() * 60).Round() * (team == 0 ? scale : -scale);
        var near = target + side;
        var far = target - side;
        if (elapsed < hit) return caster.Lerp(near, (float)(elapsed / hit));
        var age = elapsed - hit;
        // The first two passes use the opposed contact points. The third
        // repositions above the victim before descending onto the target.
        var from = age < Beat ? near : age < 2 * Beat ? far : target + new Vector2(20, -120) * scale;
        var to = age < Beat ? far : age < 2 * Beat ? near : target;
        var start = age < Beat ? 0 : age < 2 * Beat ? Beat : 2 * Beat;
        return from.MoveToward(to, (float)(age - start) * 1330 * scale);
    }

    protected override void Update()
    {
        if (Cast.Actor is not { } actor) return;
        actor.Position = PositionAt(Cast.Caster, Cast.Primary, Cast.Team, Cast.Scale, Elapsed, HitAt);
        if (Elapsed < HitAt) return;
        var beat = Math.Min(2, (int)((Elapsed - HitAt) / Beat));
        if (beat == _lastBeat) return;
        _lastBeat = beat;
        actor.RestartStrike(beat == 1, Beat);
        if (beat == 1 && Cast.Views.Count > 0) Cast.Views[0].PlayAction(BattlePose.Hurt, 0.26);
    }
}
