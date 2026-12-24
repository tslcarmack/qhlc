using System.Text.Json.Serialization;
using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>六版档只记玩家做过的选择。Completed 中每家至多一次，Ready 表示当前讨伐或交物已达成。</summary>
public sealed record FactionProgress([property: JsonRequired] Faction Allegiance,
    [property: JsonRequired] Faction Active, [property: JsonRequired] bool Ready,
    [property: JsonRequired] IReadOnlyList<Faction> Completed)
{
    public static FactionProgress New => new(Faction.Neutral, Faction.Neutral, false, []);
}

/// <summary>可从四方榜发起的操作。战果只能由战斗返回时推进。</summary>
public enum FactionAction { Accept, Withdraw, Supply, Report, Pledge }

/// <summary>主角的势力履历。允许中立时完成多家委托，正式投效后不再接外家军令。</summary>
public sealed class FactionOffice
{
    private static FactionRules Rules => FactionRules.Default;
    public FactionProgress Progress { get; private set; }
    public FactionProfile? Current => Progress.Active == Faction.Neutral ? null : Rules.Get(Progress.Active);
    public FactionProfile? Patron => Progress.Allegiance == Faction.Neutral ? null : Rules.Get(Progress.Allegiance);
    public bool HasPass => Patron != null && Reputation(Progress.Allegiance) >= Rules.PassRank;

    internal FactionOffice(FactionProgress progress)
    {
        var done = progress.Completed;
        if (done == null || done.Any(id => id == Faction.Neutral || !Enum.IsDefined(id)) ||
            done.Distinct().Count() != done.Count || done.Contains(progress.Active) || !Enum.IsDefined(progress.Active) ||
            (progress.Ready && progress.Active == Faction.Neutral) ||
            (progress.Allegiance != Faction.Neutral && (!done.Contains(progress.Allegiance) || progress.Active != Faction.Neutral)))
            throw new InvalidDataException("势力归属与委托记录矛盾");
        Progress = progress with { Completed = Array.AsReadOnly(done.ToArray()) };
    }

    /// <summary>声望取自复命和投效事实，不接受存档或界面额外指定的积分。</summary>
    public int Reputation(Faction id) => Progress.Completed.Contains(id)
        ? Rules.Get(id).Rank + (Progress.Allegiance == id ? Rules.OathRank : 0) : 0;

    /// <summary>普通遭遇与 P05 目标并行判定，单挑、错图、战败一律忽略。</summary>
    public void RecordBattle(int area, bool won, bool duel)
    {
        if (won && !duel && Current is { Patrol: true } job && job.Area == area && !Progress.Ready)
            Progress = Progress with { Ready = true };
    }

    /// <summary>规则层复核按钮条件。已交物不可撤销，避免吞掉物品或重复交付。</summary>
    public bool Allows(Faction id, FactionAction action, int area, PlayerInventory bag)
    {
        if (id == Faction.Neutral || !Enum.IsDefined(id) || Patron != null) return false;
        var house = Rules.Get(id);
        var home = area == Rules.Town;
        var active = Progress.Active == id;
        return action switch
        {
            FactionAction.Accept => home && Current == null && !Progress.Completed.Contains(id),
            FactionAction.Withdraw => home && active && !Progress.Ready,
            FactionAction.Supply => active && !Progress.Ready && !house.Patrol && area == house.Area &&
                bag.CountOf(house.Item) >= house.Count,
            FactionAction.Report => home && active && Progress.Ready,
            FactionAction.Pledge => home && Current == null && Progress.Completed.Contains(id),
            _ => false
        };
    }

    /// <summary>由城镇账户在核对归属后调用。写入失败恢复旧履历，账户负责撤销钱物。</summary>
    internal void Execute(TownAccount account, Faction id, FactionAction action)
    {
        if (!Allows(id, action, account.Area, account.Bag)) throw new InvalidOperationException("不符合军令条件");
        var before = Progress;
        var house = Rules.Get(id);
        Progress = action switch
        {
            FactionAction.Accept => before with { Active = id },
            FactionAction.Withdraw => before with { Active = Faction.Neutral },
            FactionAction.Supply => before with { Ready = true },
            FactionAction.Report => before with
            {
                Active = Faction.Neutral,
                Ready = false,
                Completed = Array.AsReadOnly<Faction>([.. before.Completed, id])
            },
            FactionAction.Pledge => before with { Allegiance = id },
            _ => throw new InvalidOperationException("未知军令")
        };
        try
        {
            account.Settle(action == FactionAction.Report ? house.Pay : 0,
                house.Item, action == FactionAction.Supply ? -house.Count : 0);
        }
        catch
        {
            Progress = before;
            throw;
        }
    }
}
