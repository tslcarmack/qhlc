namespace Qhlc.Core.Public;

/// <summary>从上到下逐行存储的 RGBA 像素，连接资源解码和 Godot 纹理创建。</summary>
public sealed class NtsRaster
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Rgba { get; }

    public NtsRaster(int width, int height, byte[] rgba)
    {
        if (width < 1 || height < 1)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (rgba.Length != width * height * 4)
            throw new ArgumentException("RGBA length must be width×height×4.", nameof(rgba));

        Width = width;
        Height = height;
        Rgba = rgba;
    }
}
