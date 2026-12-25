using Qhlc.World.Public;

namespace Qhlc.Quest.Public;

/// <summary>七版存档中的首章事实。两种结局独立保留，完成即已领经验，同行与否以名册为准。</summary>
public enum ChapterStage
{
    Opening = 0, Waiting = 1, Search = 2, Well = 3, NeedRope = 4, CarryRope = 5,
    LampReady = 6, RopeReady = 7, LampDone = 8, RopeDone = 9
}

/// <summary>近身对话提交的请求。守灯胜利只能通过战斗返回，不能由对话直接完成。</summary>
public enum ChapterAction { Begin, Ask, Borrow, Collect, Rescue, Defend, Report, Invite }

/// <summary>首章寻人状态机。只读预览不改变存档；交接时按实际地图及驻点复核。</summary>
public sealed class ChapterJournal
{
    public ChapterStage Stage { get; }
    public ChapterDefinition Story => ChapterDefinition.Default;
    public bool Completed => Stage is ChapterStage.LampDone or ChapterStage.RopeDone;

    /// <summary>旧档从等待烽火复命开始。未复命不得携带后续的任务状态。</summary>
    public ChapterJournal(ChapterStage stage, QuestStage beacon)
    {
        if (!Enum.IsDefined(stage) || stage > ChapterStage.Waiting && beacon != QuestStage.Completed ||
            stage == ChapterStage.Opening && beacon != QuestStage.Available)
            throw new InvalidDataException("碑上无名与烽火进度不一致");
        Stage = stage;
    }

    public string Objective => Stage switch
    {
        ChapterStage.Waiting => "去涿郡广场找荀采",
        ChapterStage.Search => "去卢龙口问关羽",
        ChapterStage.Well => "去卢龙口东侧找小童",
        ChapterStage.NeedRope => "向关羽借绳",
        ChapterStage.CarryRope => "回井边救出小童",
        ChapterStage.LampReady or ChapterStage.RopeReady => "回涿郡广场找荀采",
        ChapterStage.LampDone => "已完成 · 点灯引路",
        ChapterStage.RopeDone => "已完成 · 借绳救人",
        _ => Story.Title
    };

    /// <summary>无效请求返回空。Defend 只校验能否开战，未获胜不前进。</summary>
    public ChapterStage? Preview(QuestStage beacon, int area, ResidentRole role, ChapterAction action)
    {
        if (beacon != QuestStage.Completed) return null;
        if (area == Story.Square && role == ResidentRole.Xun)
            return (Stage, action) switch
            {
                (ChapterStage.Waiting, ChapterAction.Begin) => ChapterStage.Search,
                (ChapterStage.LampReady, ChapterAction.Report) => ChapterStage.LampDone,
                (ChapterStage.RopeReady, ChapterAction.Report) => ChapterStage.RopeDone,
                (_, ChapterAction.Invite) when Completed => Stage,
                _ => null
            };
        if (area != Story.Pass) return null;
        return (role, Stage, action) switch
        {
            (ResidentRole.Story, ChapterStage.Search, ChapterAction.Ask) => ChapterStage.Well,
            (ResidentRole.Story, ChapterStage.NeedRope, ChapterAction.Collect) => ChapterStage.CarryRope,
            (ResidentRole.Child, ChapterStage.Well, ChapterAction.Borrow) => ChapterStage.NeedRope,
            (ResidentRole.Child, ChapterStage.Well, ChapterAction.Defend) => Stage,
            (ResidentRole.Child, ChapterStage.CarryRope, ChapterAction.Rescue) => ChapterStage.RopeReady,
            _ => null
        };
    }

    /// <summary>按快照中的物理地图、脚底像素与驻点表编号复核。守灯战斗不能通过对话提交。</summary>
    public ChapterStage PreviewSubmission(QuestStage beacon, int areaId, int x, int y, int residentId, ChapterAction action)
    {
        var resident = CampaignRegion.Get(areaId).Residents.SingleOrDefault(r => r.Id == residentId);
        if (resident == null || !resident.Point.InReach(new(x, y)) || action == ChapterAction.Defend)
            throw new InvalidOperationException("此处不能提交任务");
        return Preview(beacon, areaId, resident.Role, action) ?? throw new InvalidOperationException("任务条件不符");
    }

    /// <summary>只有由井边对话启动且在目标地图胜利的遭遇可写入守灯结果。</summary>
    public ChapterStage AfterBattle(int area, bool lampEncounter, bool won) =>
        lampEncounter && won && Stage == ChapterStage.Well && area == Story.Pass ? ChapterStage.LampReady : Stage;
}
