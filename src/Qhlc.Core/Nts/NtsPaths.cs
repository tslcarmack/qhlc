namespace Qhlc.Core.Nts;

/// <summary>定位资源根目录和各类资源路径，供启动检查与各加载器共用。</summary>
public static class NtsPaths
{
    public static string ResolveAssetsRoot(string? overridePath = null)
    {
        if (!string.IsNullOrWhiteSpace(overridePath))
            return Path.GetFullPath(overridePath);

        var environmentRoot = Environment.GetEnvironmentVariable("NTS_ASSETS_ROOT");
        if (!string.IsNullOrWhiteSpace(environmentRoot) && HasGameData(environmentRoot))
            return Path.GetFullPath(environmentRoot);

        foreach (var start in CandidateStartDirectories())
        {
            var dir = start;
            for (var depth = 0; depth < 32 && dir is not null; depth++)
            {
                if (HasGameData(dir))
                    return dir;

                dir = Directory.GetParent(dir)?.FullName;
            }
        }

        return Directory.GetCurrentDirectory();
    }

    public static string DataDirectory(string assetsRoot) =>
        HasDirectDirectory(assetsRoot, "data")
            ? Path.Combine(assetsRoot, "data")
            : Path.Combine(assetsRoot, "assets", "data");

    public static string PicDirectory(string assetsRoot) =>
        HasDirectDirectory(assetsRoot, "pic")
            ? Path.Combine(assetsRoot, "pic")
            : Path.Combine(assetsRoot, "assets", "pic");

    public static string SoundDirectory(string assetsRoot) =>
        HasDirectDirectory(assetsRoot, "sound")
            ? Path.Combine(assetsRoot, "sound")
            : Path.Combine(assetsRoot, "assets", "sound");

    public static string JmaDirectory(string assetsRoot) =>
        HasDirectDirectory(assetsRoot, "jma")
            ? Path.Combine(assetsRoot, "jma")
            : Path.Combine(assetsRoot, "assets", "jma");

    private static IEnumerable<string> CandidateStartDirectories()
    {
        yield return AppContext.BaseDirectory;

        var cwd = Directory.GetCurrentDirectory();
        if (!string.IsNullOrEmpty(cwd))
            yield return cwd;

        var asm = typeof(NtsPaths).Assembly.Location;
        if (!string.IsNullOrEmpty(asm))
        {
            var asmDir = Path.GetDirectoryName(asm);
            if (!string.IsNullOrEmpty(asmDir))
                yield return asmDir;
        }
    }

    private static bool HasGameData(string root)
    {
        var data = DataDirectory(root);
        return File.Exists(Path.Combine(data, "Npc.Dat"))
            || File.Exists(Path.Combine(data, "Item.Dat"));
    }

    private static bool HasDirectDirectory(string root, string name) =>
        Directory.Exists(Path.Combine(root, name));
}
