using Godot;
using Qhlc.Core.Nts;

namespace Qhlc.Game;

/// <summary>战马和象阵按整图模型、动作槽缓存帧，多个临时角色共享纹理。</summary>
internal sealed class ChargeFrames(string root)
{
    internal sealed record Frame(Texture2D Texture, Vector2 Offset);
    private readonly Dictionary<(int Model, int Sequence), Frame[]> _cache = new();

    /// <summary>加载 001.jma 中的完整动作，缺少资源时返回空数组。</summary>
    public Frame[] Load(int model, int sequence)
    {
        if (_cache.TryGetValue((model, sequence), out var cached)) return cached;
        if (!NtsJma.TryReadNpcSequence(root, model, sequence, out var frames)) return [];
        return _cache[(model, sequence)] = frames.Select(f =>
        {
            var r = f.Raster;
            using var image = Image.CreateFromData(r.Width, r.Height, false, Image.Format.Rgba8, r.Rgba);
            return new Frame(ImageTexture.CreateFromImage(image), new Vector2(f.OffsetX, f.OffsetY));
        }).ToArray();
    }
}
