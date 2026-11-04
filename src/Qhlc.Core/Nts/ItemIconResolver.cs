using Qhlc.Core.Public;

namespace Qhlc.Core.Nts;

/// <summary>
/// Resolve item icon BMPs from item*.BMg archives under pic/.
/// </summary>
public static class ItemIconResolver
{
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
        var primary = iconGroup <= 0
            ? Path.Combine(picDir, "item.BMg")
            : Path.Combine(picDir, $"item{iconGroup}.BMg");
        yield return primary;

        foreach (var path in Directory.EnumerateFiles(picDir, "item*.BMg"))
        {
            if (!string.Equals(path, primary, StringComparison.OrdinalIgnoreCase))
                yield return path;
        }
    }
}
