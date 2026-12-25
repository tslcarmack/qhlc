using System.Text.Json;
using Qhlc.Player.Public;

namespace Qhlc.Save.Public;

/// <summary>管理一个剧情槽。主档完整写入后才替换，保留上次可用版本，演练不调用此类。</summary>
public sealed class CampaignStore(string path)
{
    private string Backup => path + ".bak";
    public bool Exists => File.Exists(path) || File.Exists(Backup);
    public bool Recovered { get; private set; }
    // 启动后直接新建角色时，尚未读取的旧主档不能取代已有备份。
    private bool _primaryVerified;
    private static readonly JsonSerializerOptions Json = new() { IgnoreReadOnlyProperties = true };

    /// <summary>先写同目录临时文件，再原子替换。刚从备份恢复时不能把坏主档写回备份。</summary>
    public void Write(CampaignSave save)
    {
        if (save.Version != CampaignSave.CurrentVersion) throw new NotSupportedException("不能写入未知版本");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        try
        {
            using (var file = File.Create(temp))
            {
                JsonSerializer.Serialize(file, save, Json);
                file.Flush(true);
            }
            if (File.Exists(path) && (_primaryVerified || !File.Exists(Backup))) File.Replace(temp, path, Backup);
            else File.Move(temp, path, true);
            _primaryVerified = true;
            Recovered = false;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    /// <summary>转换函数须构造独立会话。只有损坏或丢失才读备份；新版档禁止静默降级。</summary>
    public T Read<T>(Func<CampaignSave, T> restore)
    {
        _primaryVerified = false;
        try
        {
            var result = restore(Decode(path));
            _primaryVerified = true;
            Recovered = false;
            return result;
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or FileNotFoundException)
        {
            if (!File.Exists(Backup)) throw new InvalidDataException("存档不可用，未找到有效备份", ex);
            var result = restore(Decode(Backup));
            Recovered = true;
            return result;
        }
    }

    private static CampaignSave Decode(string file)
    {
        using var stream = File.OpenRead(file);
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Version", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number))
            throw new InvalidDataException("缺少存档版本");
        if (number is < 1 or > CampaignSave.CurrentVersion) throw new NotSupportedException($"不支持剧情存档版本 {number}");
        // .NET 8 的位置记录缺字段会静默填零。即使为零的字段也必须完整。
        foreach (var property in typeof(CampaignSave).GetProperties())
        {
            if (number < 3 && property.Name is nameof(CampaignSave.SkillRanks) or nameof(CampaignSave.Loadout)) continue;
            if (number < 4 && property.Name is nameof(CampaignSave.Companions) or nameof(CampaignSave.Deployed)) continue;
            if (number < 5 && property.Name == nameof(CampaignSave.Beacon)) continue;
            if (number < 7 && property.Name == nameof(CampaignSave.Chapter)) continue;
            if (number < 6 && property.Name == nameof(CampaignSave.Factions)) continue;
            if (!root.TryGetProperty(property.Name, out _)) throw new InvalidDataException($"缺少字段 {property.Name}");
        }
        var points = root.GetProperty("Spent");
        if (points.ValueKind != JsonValueKind.Object || typeof(StatPoints).GetProperties()
                .Any(p => p.CanWrite && !points.TryGetProperty(p.Name, out _)))
            throw new InvalidDataException("六维加点记录不完整");
        return root.Deserialize<CampaignSave>(Json) ?? throw new InvalidDataException("存档为空");
    }
}
