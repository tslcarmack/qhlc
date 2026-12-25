using Qhlc.Dialogue.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>单张剧情地图的交互入口。场景只读取人物与日志，提交和换区由当前会话处理。</summary>
internal sealed class QuestInteraction(GameSession session, CampaignStore store, Action travel, Action defend)
{
    internal CampaignRegion Region => session.Region;
    internal IReadOnlyList<RoadGate> Gates => session.Gates;
    internal RoadGate? GateAt(MapPoint foot) => Gates.SingleOrDefault(g => g.Contains(foot));
    internal ChapterJournal Chapter => session.Chapter;
    internal bool TrackingChapter => Journal.Progress.Stage == QuestStage.Completed;
    internal string Objective => TrackingChapter ? Chapter.Objective : Journal.Objective;
    internal string Title => TrackingChapter ? Chapter.Story.Title : Journal.Quest.Title;
    internal void FinishOpening() => session.FinishOpening(store);

    /// <summary>地图驻点按实际进度显示，避免提前接触尚未找到的小童。</summary>
    internal bool Present(Resident resident) => resident.Role switch
    {
        ResidentRole.Xun => TrackingChapter,
        ResidentRole.Child => Chapter.Stage is ChapterStage.Well or ChapterStage.NeedRope or ChapterStage.CarryRope,
        _ => true
    };

    /// <summary>返回空时使用原有烽火或城镇入口。</summary>
    internal ChapterDialogue? ReadChapter(Resident resident)
    {
        if (!TrackingChapter) return null;
        var roster = session.World.Player.Growth!.Companions;
        return resident.Role switch
        {
            ResidentRole.Xun => ChapterDialogue.Xun(Chapter, Journal.Progress.RouteId,
                roster.Known.Contains(resident.Id), roster.Eligible(resident.Id, RecruitRoute.Invite)),
            ResidentRole.Child => ChapterDialogue.Child(Chapter),
            ResidentRole.Story when Region.Id == Chapter.Story.Pass => ChapterDialogue.Guan(Chapter),
            _ => null
        };
    }

    /// <summary>战斗入口只接受井边的当前选择，胜负由战斗结束信号返回。</summary>
    internal void Submit(Resident resident, ChapterAction action)
    {
        if (!CanTalk(resident) || ReadChapter(resident)?.Choices.Any(c => c.Action == action) != true)
            throw new InvalidOperationException("当前无法执行此操作");
        if (action == ChapterAction.Defend)
        {
            if (Chapter.Preview(Journal.Progress.Stage, Region.Id, resident.Role, action) == null)
                throw new InvalidOperationException("此处无须守灯");
            defend();
        }
        else session.Advance(resident, action, store);
    }

    internal QuestJournal Journal => session.Journal;
    internal TownAccount Account { get; } = session.CreateAccount(store);
    internal NpcCharacter Actor(Resident resident) => session.Actors[resident.Role];
    internal MapPoint Foot => new(session.World.PlayerX, session.World.PlayerY);

    /// <summary>窗口打开和成交时均检查本图身份及脚底距离。</summary>
    internal bool CanTalk(Resident resident) => Present(resident) && Region.Residents.Contains(resident) && resident.Point.InReach(Foot);

    /// <summary>走入路口时由地图请求换场，候选会话再次校验出发坐标。</summary>
    internal void Travel() => travel();

    /// <summary>失败由窗口提示，可留在原处重试。</summary>
    internal void Submit(QuestCommand command)
    {
        var target = command.Action == QuestAction.OpenChest ? Region.Chest :
            Region.Residents.Single(n => n.Role == ResidentRole.Story).Point;
        if (target?.InReach(Foot) != true) throw new InvalidOperationException("请再靠近一些");
        session.Execute(command, store);
    }
}
