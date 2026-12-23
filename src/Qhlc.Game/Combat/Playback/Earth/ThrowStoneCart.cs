using Godot;
using Qhlc.Core.Nts;

namespace Qhlc.Game;

/// <summary>投石车的模型、入场与投臂帧，供投石时间轴控制。</summary>
internal sealed class ThrowStoneCart(string root)
{
    // TThrowStone draws NPC 21001 directly as 001.jma:1024 (0x620acc).
    private const int Model = 1024;
    private const double Entry = 0.8, MovingTick = 0.1, ArmTick = 0.23;
    private const float Speed = 240;
    private sealed record Frame(Texture2D Texture, Vector2 Offset);
    private readonly Dictionary<int, Frame[]> _sequences = new();
    private Vector2 _start, _dock;
    private int _direction;
    private double _begin, _arrival, _release, _end;

    internal Sprite2D Sprite { get; } = new()
    {
        Name = "ThrowStoneCart",
        Visible = false,
        Centered = false,
        ZIndex = -1
    };
    internal bool Active { get; private set; }
    internal Vector2 Launch => _dock + Vector2.Up * 70 * Sprite.Scale.Y;
    internal double Release => _release;

    private bool Load(int sequence, int count)
    {
        if (_sequences.ContainsKey(sequence)) return true;
        if (!NtsJma.TryReadNpcSequence(root, Model, sequence, out var frames) || frames.Length != count)
            return false;
        _sequences[sequence] = frames.Select(frame =>
        {
            var raster = frame.Raster;
            using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
            return new Frame(ImageTexture.CreateFromImage(image), new Vector2(frame.OffsetX, frame.OffsetY));
        }).ToArray();
        return true;
    }

    internal bool Prepare(Vector2 caster, int team, float scale)
    {
        if (!Load(team, 1) || !Load(team + 2, 5)) return false;
        _direction = team;
        Sprite.Scale = Vector2.One * scale;
        var rear = new Vector2(1, 0.5188f).Normalized() * (team == 0 ? 1 : -1);
        var from = (rear * 100).Round();
        var to = (rear * 75).Round();
        _start = caster + from * scale;
        _dock = caster + to * scale;
        var travel = from.DistanceTo(to) / Speed;
        _arrival = Entry + travel;
        // 0x695548 shares a timer across sequences. The one-frame moving pose
        // wraps on each 100 ms tick; the first stationary advance releases slot 6.
        _release = Entry + Math.Floor(travel / MovingTick) * MovingTick + ArmTick;
        return true;
    }

    internal void Play(double clock, double duration)
    {
        _begin = clock;
        _end = clock + duration;
        Active = true;
        Update(clock);
    }

    internal void Update(double clock)
    {
        if (!Active) return;
        Active = clock < _end;
        var age = clock - _begin;
        Sprite.Visible = Active && age >= Entry;
        if (!Sprite.Visible)
        {
            Sprite.Texture = null;
            return;
        }
        var moving = age < _arrival;
        var sequence = _sequences[_direction + (moving ? 0 : 2)];
        var index = age < _release ? 0 : Math.Min(4, 1 + (int)((age - _release) / ArmTick));
        var frame = sequence[index];
        Sprite.Position = moving ? _start.Lerp(_dock, (float)((age - Entry) / (_arrival - Entry))) : _dock;
        Sprite.Offset = frame.Offset;
        Sprite.Texture = frame.Texture;
    }
}
