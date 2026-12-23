using Qhlc.Core.Public;

namespace Qhlc.Core.Nts;

/// <summary>
/// 按物品表图组与图标号读取物品，兼容平铺和独立 item 子目录。
/// </summary>
public static class ItemIconResolver
{
    /// <summary>命中归档内对应的 BMP 时按纯绿透明解码；缺失则由界面显示名称。</summary>
    public static bool TryDecode(string assetsRoot, int iconGroup, int iconId, out NtsRaster raster)
    {
        raster = null!;
        var pic = NtsPaths.PicDirectory(assetsRoot);
        if (!Directory.Exists(pic))
            return false;

        var entry = $"{iconId}.bmp";
        foreach (var path in CandidateArchives(pic, iconGroup))
        {
            if (!File.Exists(path))
                continue;

            try
            {
                var arch = NtsArchive.Open(path);
                if (!arch.TryReadEntry(entry, out var bmp) || bmp.Length == 0)
                    continue;

                raster = NtsBmp.Decode(bmp, NtsBmpKey.PureGreen);
                return raster.Width > 0 && raster.Height > 0;
            }
            catch
            {
                // try next archive
            }
        }

        return false;
    }

    private static IEnumerable<string> CandidateArchives(string picDir, int iconGroup)
    {
        var groupName = iconGroup <= 0 ? "item.BMg" : $"item{iconGroup}.BMg";
        var folder = Path.Combine(picDir, "item");
        var nested = Directory.Exists(folder);
        if (nested)
        {
            yield return Path.Combine(folder, groupName);
            yield return Path.Combine(folder, $"{iconGroup}.BMg");
        }
        yield return Path.Combine(picDir, groupName);

        // 旧表中部分组没有同名归档，保留原有按条目查找的兼容路径。
        var others = Directory.EnumerateFiles(picDir, "item*.BMg");
        if (nested) others = Directory.EnumerateFiles(folder, "*.BMg").Concat(others);
        foreach (var path in others.Order(StringComparer.OrdinalIgnoreCase))
            if (!string.Equals(Path.GetFileName(path), groupName, StringComparison.OrdinalIgnoreCase))
                yield return path;
    }
}
