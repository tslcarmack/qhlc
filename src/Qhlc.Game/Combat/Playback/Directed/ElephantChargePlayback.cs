using Godot;
using Qhlc.Combat.Public;

namespace Qhlc.Game;

/// <summary>象阵共用出场、分道、穿越判定和回收。领象可在冲锋前单独入场并攻击。</summary>
internal abstract class ElephantChargePlayback(SkillContext cast, ChargeFrames cache, int model) : SkillPlayback(cast)
{
    private readonly List<(Sprite2D Sprite, Vector2 From, Vector2 To, double At, double Duration, ChargeFrames.Frame[] Frames, bool Strike)> _tracks = [];
    protected bool Left => Cast.Team == 0;
    // 0x653868、0x664cec：前后投影 60、860。跑速与动画频率按同类冲锋估计。
    private const float Speed = 480;
    protected double Travel(Vector2 from, Vector2 to) => from.DistanceTo(to) / (Speed * Cast.Scale);

    /// <summary>同一领象可分段使用跑动槽 1/5 和挥击槽 34/35。</summary>
    protected Sprite2D Track(Vector2 from, Vector2 to, double at, double duration, Sprite2D? actor = null, bool strike = false)
    {
        var frames = cache.Load(model, strike ? (Left ? 34 : 35) : (Left ? 1 : 5));
        if (actor == null)
        {
            actor = new Sprite2D { Name = $"Elephant{_tracks.Count}", Centered = false, Visible = false, Scale = Vector2.One * Cast.Scale };
            Cast.Player.AddChild(actor);
        }
        if (frames.Length == 0) GD.PushWarning($"Missing charge sequence for {model}");
        _tracks.Add((actor, from, to, at, duration, frames, strike));
        FinishAt = Math.Max(FinishAt, at + duration);
        return actor;
    }

    /// <summary>以指定阵位的双轴越线时刻作为命中点；行列偏移以战场像素给出。</summary>
    protected double Charge(Vector2 origin, Vector2[] offsets, double at, int marker)
    {
        var path = ((Cast.Forward * 860).Round() - (Cast.Forward * 60).Round()) * Cast.Scale;
        var start = origin + (Cast.Forward * 60).Round() * Cast.Scale;
        var duration = Travel(start, start + path);
        foreach (var offset in offsets)
        {
            var from = start + offset * Cast.Scale;
            Track(from, from + path, at, duration);
        }
        var ratio = (Cast.RankCenter(1 - Cast.Team, 0) - start - offsets[marker] * Cast.Scale) / path;
        var hit = at + duration * Math.Clamp(Math.Max(ratio.X, ratio.Y), 0, 1);
        // 中线两侧向外散开；后排稍晚被撞到。距离按 800x600 战场调校，逻辑命中仍在越线时。
        var across = new Vector2(-Math.Abs(Cast.Forward.Y), Math.Abs(Cast.Forward.X));
        for (var i = 0; i < Cast.Views.Count; i++)
        {
            var (row, column) = BattleFormation.Cell(Cast.Views[i].Slot);
            var lane = (Cast.Targets[i] - Cast.RankCenter(1 - Cast.Team, row)).Dot(across);
            var side = Math.Abs(lane) < 1 ? (row == 0 ? 1 : -1) : Math.Sign(lane);
            var delay = row * BattleLayout.RowStep.Length() / Speed;
            var push = Cast.Forward * (model == 1468 ? 86 : 66) + across * (side * (76 + column % 3 * 9));
            React(hit + delay, 0.92, push, 42 + column % 3 * 9, fall: true, index: i);
        }
        return hit;
    }

    protected override void Update()
    {
        foreach (var track in _tracks)
        {
            var age = Elapsed - track.At;
            if (age < 0 || track.Frames.Length == 0) continue;
            track.Sprite.Visible = age < track.Duration;
            if (!track.Sprite.Visible) continue;
            // 0x664f0f：挥击到第二帧后停留，不在等待冲阵期间循环攻击。
            var index = (int)(age * 10);
            var frame = track.Frames[track.Strike ? Math.Min(index, track.Frames.Length - 1) : index % track.Frames.Length];
            track.Sprite.Texture = frame.Texture;
            track.Sprite.Offset = frame.Offset;
            track.Sprite.Position = track.From.Lerp(track.To, (float)(age / track.Duration));
        }
    }

    internal override void Cleanup()
    {
        foreach (var sprite in _tracks.Select(t => t.Sprite).Distinct())
            if (GodotObject.IsInstanceValid(sprite)) sprite.Free();
        _tracks.Clear();
        base.Cleanup();
    }
}
