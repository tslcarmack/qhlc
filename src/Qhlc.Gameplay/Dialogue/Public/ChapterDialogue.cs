using Qhlc.Quest.Public;

namespace Qhlc.Dialogue.Public;

/// <summary>按任务人物与当前进度展开对白；页面切换不提交，只有末页提供操作。</summary>
public sealed record ChapterDialogue(string[] Pages, params ChapterChoice[] Choices)
{
    /// <summary>荀采依据烽火路线识别信物，已入册时不再发出邀约。</summary>
    public static ChapterDialogue Xun(ChapterJournal chapter, string route, bool known, bool eligible)
    {
        var lines = chapter.Story.Lines;
        return chapter.Stage switch
        {
            ChapterStage.Waiting => new([lines[route], lines[known ? "known" : "ask"]],
                new ChapterChoice("去问关羽", ChapterAction.Begin)),
            ChapterStage.LampReady or ChapterStage.RopeReady =>
                new([lines[chapter.Stage == ChapterStage.LampReady ? "lampEnd" : "ropeEnd"], lines["report"]],
                    new ChapterChoice("写下姓名", ChapterAction.Report)),
            _ when chapter.Completed => new([lines["after"]], eligible ? [new("邀她同行", ChapterAction.Invite)] : []),
            _ => new(["关羽守在卢龙口。若有那孩子的下落，请务必回来告诉我。"])
        };
    }

    /// <summary>只有寻人或借绳阶段替换原来的关羽对白。</summary>
    public static ChapterDialogue? Guan(ChapterJournal chapter) => chapter.Stage switch
    {
        ChapterStage.Search => new([chapter.Story.Lines["pass"]], new ChapterChoice("去找小童", ChapterAction.Ask)),
        ChapterStage.NeedRope => new([chapter.Story.Lines["rope"]], new ChapterChoice("接过缰绳", ChapterAction.Collect)),
        _ => null
    };

    /// <summary>井边的两种解法互斥；未开战或败逃后仍允许重选。</summary>
    public static ChapterDialogue Child(ChapterJournal chapter) => chapter.Stage switch
    {
        ChapterStage.Well => new([chapter.Story.Lines["well"]],
            new("点灯迎战", ChapterAction.Defend), new("去借绳", ChapterAction.Borrow)),
        ChapterStage.CarryRope => new([chapter.Story.Lines["rescue"]], new ChapterChoice("拉他上来", ChapterAction.Rescue)),
        _ => new(["我在井下等你，快去找关将军借绳吧！"])
    };
}

/// <summary>首章按钮只携带意图，不传递经验、武将或目标进度。</summary>
public sealed record ChapterChoice(string Label, ChapterAction Action);
