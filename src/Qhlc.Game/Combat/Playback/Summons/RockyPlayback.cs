using Godot;

namespace Qhlc.Game;

/// <summary>三种岩怪共用的三次砸地循环，规格决定裂纹帧段、尘土分布和回摆帧。</summary>
internal class RockyPlayback(SkillContext cast) : SummonPlayback(cast)
{
    private const int Blows = 3;
    private double _recover;
    private int _round = -1;
    private readonly Vector2[] _offsets = new Vector2[cast.Views.Count];
    private readonly Vector2[] _previous = new Vector2[cast.Views.Count];

    protected override double Schedule()
    {
        Charge([10165, 10170]);
        var body = Cast.Program.Style switch
        {
            "TRocky1" => Cast.Team == 0 ? 10235 : 10226,
            "TRocky2" => Cast.Team == 0 ? 10241 : 10232,
            _ => Cast.Team == 0 ? 10238 : 10229
        };
        var front = Large ? Cast.RankCenter(1 - Cast.Team, 0) :
            Cast.Primary - BattleLayout.RowStep * (Cast.Team == 0 ? -1 : 1) * Cast.TargetRow * Cast.Scale;
        var anchor = front - (Cast.Forward * 100).Round() * Cast.Scale;
        var ready = Cast.Strip(body + 1);
        var slam = Cast.Strip(body + 2);
        var at = Emit(Cast.Strip(body), anchor, 0);
        at += Emit(ready, anchor, at);
        PlayImpactSound = false;
        // TRocky 状态 5/6：正放到顶后发声，倒放结束才允许下一击。
        for (var round = 0; round < Blows; round++)
        {
            at += Emit(slam with { First = Large && round > 0 ? 2 : 1 }, anchor, at);
            ImpactSounds.Add(at);
            at += Emit(slam with { First = 4, Last = 1 }, anchor, at);
        }
        _recover = at;
        for (var round = 0; round < Blows; round++)
            Ground(round, ImpactSounds[round], round + 1 < Blows ? ImpactSounds[round + 1] : _recover);
        for (var i = 0; i < 2; i++) at += Emit(ready with { Interval = Small || Large ? 150 : 100 }, anchor, at);
        FinishAt = Math.Max(at, _recover + 0.9);
        return ImpactSounds[0];
    }

    private void Ground(int round, double hit, double end)
    {
        var dust = Cast.Strip(10016);
        var first = 1 + round * (Large ? 2 : 1);
        var crack = Cast.Strip(10171) with { First = first, Last = first + 1 };
        if (Large)
        {
            var center = Cast.RankCenter(1 - Cast.Team, 0);
            foreach (var column in new[] { 1, 3, 2 })
            {
                var lane = center + new Vector2(-60, 30) * (column - 2) * Cast.Scale;
                Emit(dust, lane - Cast.Forward * Random.Shared.Next(10, 40) * Cast.Scale, hit);
                if (column != 2) Emit(crack, lane - Cast.Forward * Random.Shared.Next(30, 60) * Cast.Scale, hit, end - hit);
            }
            return;
        }
        var ground = Cast.Primary - (Cast.Forward * 120).Round() * Cast.Scale;
        if (Small)
        {
            Emit(dust, ground, hit);
            Emit(crack with { Bottom = 106 }, ground, hit, end - hit);
            return;
        }
        var left = Cast.Team == 0;
        Emit(dust with { X = left ? 22 : 47 }, ground, hit);
        Emit(crack with { X = left ? 28 : 53, Y = -39, Bottom = left ? 80 : 172 }, ground, hit, end - hit);
        Emit(dust with { X = left ? -62 : 35, Y = left ? -25 : 0, Bottom = 80 }, ground, hit);
        Emit(crack with { X = left ? -62 : 21, Y = left ? -39 : 0, Bottom = 141 }, ground, hit, end - hit);
    }

    protected override void Update()
    {
        if (Elapsed < HitAt) return;
        // 每次砸地只抽一次方向，不随渲染帧率改变。最后一次回摆时开始归位。
        while (_round + 1 < Blows && Elapsed >= ImpactSounds[_round + 1])
        {
            _round++;
            for (var i = 0; i < _offsets.Length; i++)
            {
                _previous[i] = _offsets[i];
                _offsets[i] = Cast.Forward * (Random.Shared.Next(2) == 0 ? -60 : 60) * Cast.Scale;
                if (_round == 0 && WasHit(Cast.Views[i])) Cast.Views[i].SetDazed(true);
            }
        }
        var time = Elapsed - ImpactSounds[_round];
        for (var i = 0; i < _offsets.Length; i++)
        {
            var view = Cast.Views[i];
            if (!WasHit(view)) continue;
            view.Knockdown = Elapsed < _recover ? (_offsets[i].X > 0, time) : null;
            var t = (float)Math.Min(1, time / 0.375);
            var offset = _previous[i].Lerp(_offsets[i], t) + Vector2.Up * (4 * 22 * t * (1 - t)) * Cast.Scale;
            view.SkillMotion.Position = offset.MoveToward(Vector2.Zero, (float)Math.Max(0, Elapsed - _recover) * 240 * Cast.Scale);
        }
    }

    internal override void Cleanup()
    {
        foreach (var target in Cast.Views)
        {
            target.Knockdown = null;
            if (GodotObject.IsInstanceValid(target) && target.IsInsideTree()) target.SetDazed(false);
        }
        base.Cleanup();
    }
}
