using System.Text.Json;
using System.Text.Json.Serialization;
using Qhlc.Inventory.Public;
using Qhlc.World.Public;

namespace Qhlc.Quest.Public;

/// <summary>单个委托的两地、对话和互斥路线。只读原型不保存玩家状态。</summary>
public sealed record QuestDefinition(string Title, int Home, int Field, string Offer, string Waiting,
    QuestReward ChestReward, IReadOnlyList<QuestRoute> Routes)
{
    public static QuestDefinition Beacon { get; } = Load();

    private static QuestDefinition Load()
    {
        using var stream = typeof(QuestDefinition).Assembly.GetManifestResourceStream("Qhlc.Quest.beacon.json")
            ?? throw new InvalidDataException("缺少烽火委托表");
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var q = JsonSerializer.Deserialize<QuestDefinition>(stream, options);
        if (q == null || q.Routes is not { Count: 2 } || q.Routes.DistinctBy(r => r.Id).Count() != q.Routes.Count ||
            q.Home == q.Field || !CampaignRegion.Get(q.Home).Residents.Any(r => r.Role == ResidentRole.Story) ||
            !CampaignRegion.Get(q.Field).Residents.Any(r => r.Role == ResidentRole.Story) || CampaignRegion.Get(q.Field).Chest == null ||
            q.ChestReward is not { Valid: true } || q.Routes.Any(r => !Enum.IsDefined(r.Goal) ||
                r.Reward is not { Valid: true } || new[] { r.Id, r.Choice, r.Task, r.Dispatch, r.FieldLine,
                    r.Report, r.Ending, q.Title, q.Offer, q.Waiting }.Any(string.IsNullOrWhiteSpace)))
            throw new InvalidDataException("委托地点、路线或奖励无效");
        return q with { Routes = Array.AsReadOnly(q.Routes.ToArray()) };
    }
}

/// <summary>分支编号持久化，不使用台词或按钮序号作为标识。</summary>
public sealed record QuestRoute(string Id, QuestGoal Goal, string Choice, string Task, string Dispatch,
    string FieldLine, string Report, string Ending, QuestReward Reward);

/// <summary>推进目标的事件来源，战斗结果由 Game 层转交。</summary>
public enum QuestGoal { Victory = 1, Talk }

/// <summary>一次性物品奖励，名称和编号复用背包药品目录。</summary>
public sealed record QuestReward(int Item, int Count)
{
    internal bool Valid => Count > 0 && Medicine.All.Any(m => m.Id == Item);
    public string Label => $"{Medicine.All.Single(m => m.Id == Item).Name} ×{Count}";
}
