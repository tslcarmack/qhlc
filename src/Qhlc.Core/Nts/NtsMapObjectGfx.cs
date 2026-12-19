using System.Text.RegularExpressions;
using Qhlc.Core.Public;

namespace Qhlc.Core.Nts;

/// <summary>
/// Load map object BMP overlays from Images*.BMg (tsdocs §05.2 step 4).
/// </summary>
public sealed class NtsMapObjectGfx
{
    private static readonly Regex ImagesArchivePattern = new(
        @"^images.*\.bmg$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private readonly string _picDir;
    private readonly Dictionary<string, NtsArchive> _openArchives = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, NtsRaster> _cache = new();
    private readonly HashSet<int> _missing = new();

    public NtsMapObjectGfx(string assetsRoot)
    {
        _picDir = NtsPaths.PicDirectory(assetsRoot);
    }

    /// <summary>
    /// Try load object <paramref name="objectId"/> as green-keyed first frame.
    /// </summary>
    public bool TryLoad(int objectId, out NtsRaster raster)
    {
        if (_cache.TryGetValue(objectId, out raster!))
            return true;

        raster = null!;
        if (_missing.Contains(objectId) || !Directory.Exists(_picDir))
            return false;

        if (TryReadOverlay($"{objectId}.bmp", out var full))
        {
            _cache[objectId] = raster = NtsBmp.TakeFirstFrame(full);
            return true;
        }
        _missing.Add(objectId);
        return false;
    }

    // FField images are complete canvases, not vertical animation strips.
    public bool TryLoadBattlefield(byte group, out NtsRaster raster) =>
        TryReadOverlay($"FField{group}.bmp", out raster);

    private bool TryReadOverlay(string entryName, out NtsRaster raster)
    {
        raster = null!;
        if (!Directory.Exists(_picDir)) return false;
        foreach (var path in Directory.EnumerateFiles(_picDir).Order(StringComparer.OrdinalIgnoreCase))
        {
            if (!ImagesArchivePattern.IsMatch(Path.GetFileName(path)))
                continue;

            if (!_openArchives.TryGetValue(path, out var archive))
            {
                try
                {
                    archive = NtsArchive.Open(path, directoryOnly: true);
                }
                catch
                {
                    continue;
                }

                _openArchives[path] = archive;
            }

            if (!archive.TryReadEntry(entryName, out var bmp))
                continue;

            try
            {
                raster = NtsBmp.Decode(bmp, NtsBmpKey.PureGreen);
                return true;
            }
            catch (InvalidDataException) { continue; }
        }
        return false;
    }

    /// <summary>Stateless one-shot helper for tests.</summary>
    public static bool TryLoad(string assetsRoot, int objectId, out NtsRaster raster)
    {
        var gfx = new NtsMapObjectGfx(assetsRoot);
        return gfx.TryLoad(objectId, out raster);
    }

}
