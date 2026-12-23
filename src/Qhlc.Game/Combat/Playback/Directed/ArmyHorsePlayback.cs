using Godot;

namespace Qhlc.Game;

/// <summary>万马奔腾的分道运动时间轴，结束时释放本次临时显示对象。</summary>
internal class ArmyHorsePlayback(SkillContext cast, ChargeFrames cache) : SkillPlayback(cast)
{
    private const double Entry = 0.8;
    private const float Speed = 480;
    private ChargeFrames.Frame[] _frames = [];
    private readonly List<Sprite2D> _horses = [];
    private Vector2 _start, _path;

    protected override double Schedule()
    {
        var charge = Emit(Cast.Strip(10080) with { X = 6 }, Cast.Caster, 0);
        // NPC 18001 的整图模型为 1010。
        _frames = cache.Load(1010, Cast.Team == 0 ? 1 : 5);
        if (_frames.Length == 0)
        {
            Cast.Player.LastSource = "missing-horse";
            GD.PushWarning("ArmyHorse: missing 001.jma:1010 run sequence");
            return charge;
        }
        // 0x621c60 receives start Y at ebp+0x10, end X at +0xc and end Y at +8.
        // Both axes travel from the 50px projection to the 850px projection.
        var near = (Cast.Forward * 50).Round();
        var far = (Cast.Forward * 850).Round();
        _start = Cast.Home + near * Cast.Scale;
        _path = (far - near) * Cast.Scale;
        var duration = _path.Length() / (Cast.Scale * Speed);
        FinishAt = Entry + duration;
        ReleaseSound = Entry;
        var stride = 51 * Cast.Scale / Math.Abs(_path.X);
        for (var i = 0; i < 5; i++)
        {
            var lane = Lane(i);
            var horse = new Sprite2D { Name = $"ArmyHorse{i}", Centered = false, Visible = false, Scale = Vector2.One * Cast.Scale };
            Cast.Player.AddChild(horse);
            _horses.Add(horse);
            // 0x621d6c samples cells 2,4,6 at the last three positions spaced >50px apart.
            for (var step = 1; step * stride < 1; step++)
                for (var age = 0; age < Math.Min(3, step); age++)
                {
                    var cell = 3 + age * 2;
                    var point = lane + _path * ((step - age) * stride);
                    var strip = Cast.Strip(10016) with { First = cell, Last = cell };
                    Emit(strip, point, Entry + duration * step * stride, duration * Math.Min(stride, 1 - step * stride));
                }
        }
        // Slot 3 must cross BOTH coordinates of the opposing front centre.
        var crossing = (Cast.RankCenter(1 - Cast.Team, 0) - _start) / _path;
        return Entry + duration * Math.Clamp(Math.Max(crossing.X, crossing.Y), 0, 1);
    }

    private Vector2 Lane(int index)
    {
        var lane = Cast.Team == 0 ? index - 2 : 2 - index;
        return _start + new Vector2(Math.Max(0, -lane), Math.Max(0, lane)) * (Cast.Team == 0 ? 60 : -60) * Cast.Scale;
    }

    protected override void Update()
    {
        if (Elapsed < Entry || Elapsed >= FinishAt || _frames.Length == 0) return;
        var progress = (float)((Elapsed - Entry) / (FinishAt - Entry));
        var frame = _frames[(int)((Elapsed - Entry) * 10) % _frames.Length];
        for (var i = 0; i < _horses.Count; i++)
        {
            var horse = _horses[i];
            horse.Position = Lane(i) + _path * progress;
            horse.Offset = frame.Offset;
            horse.Texture = frame.Texture;
            horse.Visible = true;
        }
    }

    internal override void Cleanup()
    {
        foreach (var horse in _horses)
            if (GodotObject.IsInstanceValid(horse)) horse.Free();
        _horses.Clear();
        base.Cleanup();
    }
}
