using Qhlc.Quest.Public;

namespace Qhlc.Dialogue.Public;

/// <summary>根据所在区域和委托阶段展开人物对白。只生成可选操作，关闭窗口不提交。</summary>
public sealed record QuestDialogue(string Line, IReadOnlyList<DialogueChoice> Choices)
{
    /// <summary>供当前地图的说话人使用，不能跨区交信或复命。</summary>
    public static QuestDialogue Read(QuestJournal journal, int area)
    {
        var q = journal.Quest;
        var route = journal.Route;
        if (area == q.Field)
        {
            if (journal.Progress.Stage != QuestStage.Active)
                return new(route == null ? q.Waiting : "乡亲们已经上路，关口有我守着。", []);
            return new(route!.FieldLine, route.Goal == QuestGoal.Talk
                ? [new("交付密信", new(QuestAction.Deliver))] : []);
        }
        if (area != q.Home) throw new InvalidOperationException("此地没有委托人");
        return journal.Progress.Stage switch
        {
            QuestStage.Available => new(q.Offer, q.Routes.Select(r =>
                new DialogueChoice(r.Choice, new(QuestAction.Accept, r.Id))).ToArray()),
            QuestStage.Active => new(route!.Dispatch, []),
            QuestStage.Ready => new(route!.Report, [new("复命领赏", new(QuestAction.Report))]),
            _ => new(route!.Ending, [])
        };
    }
}

/// <summary>显示文字与实际操作分开，调整台词不影响存档。</summary>
public sealed record DialogueChoice(string Label, QuestCommand Command);
