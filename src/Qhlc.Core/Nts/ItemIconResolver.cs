using Qhlc.Core.Public;

namespace Qhlc.Core.Nts;

/// <summary>按归档条目索引物品图，只读目录，命中后才按需加载 BMP。与物品限制位无关。</summary>
public sealed class ItemIconResolver
{
    private readonly Dictionary<string, List<NtsArchive>> _sources = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>先查独立 item 目录，再查平铺资源。同名条目按包名排序，损坏时继续查找。</summary>
    public ItemIconResolver(string assetsRoot)
    {
        var pic = NtsPaths.PicDirectory(assetsRoot);
        Index(Path.Combine(pic, "item"), "*.BMg");
        Index(pic, "item*.BMg");
    }

    private void Index(string directory, string pattern)
    {
        if (!Directory.Exists(directory)) return;
        var options = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive };
        foreach (var path in Directory.EnumerateFiles(directory, pattern, options).Order(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var archive = NtsArchive.Open(path, directoryOnly: true);
                foreach (var entry in archive.EntryNames)
                {
                    if (!_sources.TryGetValue(entry, out var sources)) _sources[entry] = sources = [];
                    sources.Add(archive);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                // 可选图包损坏不影响其他包和文字入口。
            }
        }
    }

    /// <summary>传入 Item.Dat 的 +24 图号，不是物品编号。无可用图像时返回 false。</summary>
    public bool TryDecode(int iconId, out NtsRaster raster)
    {
        raster = null!;
        var entry = $"{iconId}.bmp";
        if (!_sources.TryGetValue(entry, out var sources)) return false;
        foreach (var archive in sources)
        {
            try
            {
                if (!archive.TryReadEntry(entry, out var bmp) || bmp.Length == 0) continue;
                var image = NtsBmp.Decode(bmp, NtsBmpKey.PureGreen);
                if (image.Width <= 0 || image.Height <= 0) continue;
                raster = image;
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException
                or NotSupportedException or ArgumentException or OverflowException)
            {
                // 目录可用并不保证条目内容可解码。
            }
        }
        return false;
    }
}
