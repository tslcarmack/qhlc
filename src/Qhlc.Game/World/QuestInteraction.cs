using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>单张剧情地图的交互入口。场景只读取人物与日志，提交和换区由当前会话处理。</summary>
internal sealed class QuestInteraction(GameSession session, CampaignStore store, Action travel)
{
    internal CampaignRegion Region => session.Region;
    internal IReadOnlyList<RoadGate> Gates => session.Gates;
    internal RoadGate? GateAt(MapPoint foot) => Gates.SingleOrDefault(g => g.Contains(foot));
    internal QuestJournal Journal => session.Journal;
    internal TownAccount Account { get; } = session.CreateAccount(store);
    internal NpcCharacter Actor(Resident resident) => session.Actors[resident.Role];
    internal MapPoint Foot => new(session.World.PlayerX, session.World.PlayerY);

    /// <summary>窗口打开和成交时均检查本图身份及脚底距离。</summary>
    internal bool CanTalk(Resident resident) => Region.Residents.Contains(resident) && resident.Point.InReach(Foot);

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
