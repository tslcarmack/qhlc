using System.Text.RegularExpressions;

namespace Qhlc.Core.Nts;

/// <summary>按需建立地图归档目录索引，按场景编号取出 JPEG 拼块。</summary>
public sealed class MapTileArchive(string assetsRoot)
{
    private static readonly Regex MapArchivePattern = new(
        @"^map.*\.(jmg|bmg)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly List<NtsArchive> _opened = [];
    private string[]? _paths;

    /// <summary>按场景编号查找拼块，复用已经打开的归档目录。</summary>
    public bool TryReadJpeg(int sceneId, out byte[] jpeg)
    {
        var entry = $"{sceneId}.jpg";
        _paths ??= Discover();
        for (var i = 0; i < _paths.Length; i++)
        {
            if (i == _opened.Count) _opened.Add(NtsArchive.Open(_paths[i], directoryOnly: true));
            if (_opened[i].TryReadEntry(entry, out jpeg)) return true;
        }
        jpeg = [];
        return false;
    }

    private string[] Discover()
    {
        var directory = NtsPaths.PicDirectory(assetsRoot);
        return Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory).Where(p => MapArchivePattern.IsMatch(Path.GetFileName(p))).ToArray()
            : [];
    }
}
