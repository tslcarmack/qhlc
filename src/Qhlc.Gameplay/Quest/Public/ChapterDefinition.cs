using System.Text.Json;
using Qhlc.World.Public;

namespace Qhlc.Quest.Public;

/// <summary>序章分页与寻人任务共用的章节配置；地图编号为物理地图，不是城镇服务区。</summary>
public sealed record ChapterDefinition(string Title, int Square, int Pass, int Officer, int Experience,
    ChapterPage[] Opening, Dictionary<string, string> Lines)
{
    public static ChapterDefinition Default { get; } = Load();

    private static ChapterDefinition Load()
    {
        using var stream = typeof(ChapterDefinition).Assembly.GetManifestResourceStream("Qhlc.Quest.nameless.json")
            ?? throw new InvalidDataException("缺少首章配置");
        var story = JsonSerializer.Deserialize<ChapterDefinition>(stream);
        string[] keys = ["guard", "signal", "ask", "known", "pass", "well", "rope", "rescue", "lampEnd", "ropeEnd", "report", "after"];
        if (story == null || string.IsNullOrWhiteSpace(story.Title) || story.Experience <= 0 ||
            story.Opening is not { Length: > 0 } || story.Opening.Any(p => string.IsNullOrWhiteSpace(p.Speaker) || string.IsNullOrWhiteSpace(p.Text)) ||
            story.Lines == null || keys.Any(key => string.IsNullOrWhiteSpace(story.Lines.GetValueOrDefault(key))) ||
            !CampaignRegion.Get(story.Square).Residents.Any(r => r.Role == ResidentRole.Xun && r.Id == story.Officer) ||
            !CampaignRegion.Get(story.Pass).Residents.Any(r => r.Role == ResidentRole.Child))
            throw new InvalidDataException("首章对白或驻点无效");
        return story;
    }
}

/// <summary>序章的一页，显示说话人或环境声提示和正文。</summary>
public sealed record ChapterPage(string Speaker, string Text);
