using System.Text.Json.Serialization;
using Qhlc.Inventory.Public;
using Qhlc.World.Public;

namespace Qhlc.Quest.Public;

/// <summary>五版档中的烽火委托事实。阶段与路线决定后续选择，宝箱独立于接取、交付。</summary>
public sealed record QuestProgress([property: JsonRequired] QuestStage Stage,
    [property: JsonRequired] string RouteId, [property: JsonRequired] bool ChestOpened)
{
    public static QuestProgress New => new(QuestStage.Available, "", false);
}

/// <summary>已交付即已发奖，不另存可能互相矛盾的领奖标志。</summary>
public enum QuestStage { Available, Active, Ready, Completed }

/// <summary>人物和宝箱可请求的操作。战果不能通过对话选项提交。</summary>
public enum QuestAction { Accept, Deliver, Report, OpenChest }

/// <summary>任务操作请求，只有接取委托时携带路线编号。</summary>
public sealed record QuestCommand(QuestAction Action, string RouteId = "");

/// <summary>待提交的状态与奖励，持久化成功后才替换当前日志。</summary>
public sealed record QuestChange(QuestProgress Next, QuestReward? Reward = null);

/// <summary>以不可变进度推导目标与合法迁移；对话、地图和战后结算共享同一套前置校验。</summary>
public sealed class QuestJournal
{
    public QuestDefinition Quest { get; }
    public QuestProgress Progress { get; }
    public QuestRoute? Route { get; }

    /// <summary>还原时拒绝未知路线、缺字段及未接取却携带分支的存档。</summary>
    public QuestJournal(QuestDefinition quest, QuestProgress progress)
    {
        Quest = quest;
        Progress = progress;
        Route = quest.Routes.SingleOrDefault(r => r.Id == progress.RouteId);
        if (!Enum.IsDefined(progress.Stage) || (progress.Stage == QuestStage.Available
            ? progress.RouteId != "" : Route == null))
            throw new InvalidDataException("任务路线和阶段不一致");
    }

    private CampaignRegion Home => CampaignRegion.Get(Quest.Home);

    /// <summary>任务追踪与日志共用的下一步提示。</summary>
    public string Objective => Progress.Stage switch
    {
        QuestStage.Available => $"在{Home.Name}拜见{Home.SpeakerName}",
        QuestStage.Active => Route!.Task,
        QuestStage.Ready => $"回{Home.Name}向{Home.SpeakerName}复命",
        _ => "已完成 · " + Route!.Choice
    };

    /// <summary>只认目标地图的普通胜利，其他战果返回原日志。</summary>
    public QuestJournal AfterBattle(int area, bool won, bool duel) =>
        won && !duel && area == Quest.Field && Progress.Stage == QuestStage.Active && Route!.Goal == QuestGoal.Victory
            ? new(Quest, Progress with { Stage = QuestStage.Ready }) : this;

    /// <summary>同步写盘时让快照包含新库存和进度。失败撤销本次入袋，调用者保留旧日志。</summary>
    public QuestJournal Commit(int area, QuestCommand command, PlayerInventory bag, Action<QuestProgress> persist)
    {
        var change = Preview(area, command) ?? throw new InvalidOperationException("此事已办或条件不符");
        var next = new QuestJournal(Quest, change.Next);
        if (change.Reward is { } item && !bag.TryAdd(item.Item, item.Count))
            throw new InvalidOperationException("行囊无法再放入此物");
        try
        {
            persist(change.Next);
            return next;
        }
        catch
        {
            if (change.Reward is { } reward) bag.TryRemove(reward.Item, reward.Count);
            throw;
        }
    }

    /// <summary>复核当前区域和阶段。返回空代表无效请求，预览本身不修改库存或进度。</summary>
    public QuestChange? Preview(int area, QuestCommand command)
    {
        var home = area == Quest.Home;
        var field = area == Quest.Field;
        return command.Action switch
        {
            QuestAction.Accept when home && Progress.Stage == QuestStage.Available &&
                Quest.Routes.Any(r => r.Id == command.RouteId) =>
                    new(Progress with { RouteId = command.RouteId, Stage = QuestStage.Active }),
            QuestAction.Deliver when field && Progress.Stage == QuestStage.Active && Route!.Goal == QuestGoal.Talk =>
                new(Progress with { Stage = QuestStage.Ready }),
            QuestAction.Report when home && Progress.Stage == QuestStage.Ready =>
                new(Progress with { Stage = QuestStage.Completed }, Route!.Reward),
            QuestAction.OpenChest when field && !Progress.ChestOpened =>
                new(Progress with { ChestOpened = true }, Quest.ChestReward),
            _ => null
        };
    }
}
