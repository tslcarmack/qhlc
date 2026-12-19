using Godot;
using Qhlc.Core.Nts;

namespace Qhlc.Game;

/// <summary>按朝向缓存万马奔腾的坐骑动画，避免每次施法重新解码。</summary>
internal sealed class HorseFrames(string root)
{
    internal sealed record Frame(Texture2D Texture, Vector2 Offset);
    private readonly Dictionary<int, Frame[]> _cache = new();

    public Frame[] Load(int direction)
    {
        if (_cache.TryGetValue(direction, out var cached)) return cached;
        // TArmyHorse creates five NPC 18001 instances; 0x621cbe draws model 1010.
        if (!NtsJma.TryReadNpcSequence(root, 1010, direction, out var frames)) return [];
        return _cache[direction] = frames.Select(f =>
        {
            var r = f.Raster;
            using var image = Image.CreateFromData(r.Width, r.Height, false, Image.Format.Rgba8, r.Rgba);
            return new Frame(ImageTexture.CreateFromImage(image), new Vector2(f.OffsetX, f.OffsetY));
        }).ToArray();
    }
}
