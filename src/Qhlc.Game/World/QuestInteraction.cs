using Qhlc.Player.Public;
using Qhlc.Quest.Public;
using Qhlc.Save.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>单张剧情地图的交互入口。场景只读取人物与日志，提交和换区由当前会话处理。</summary>
internal sealed class QuestInteraction(GameSession session, CampaignStore store, Action travel)
{
    internal CampaignRegion Region => session.Region;
    internal QuestJournal Journal => session.Journal;
    internal NpcCharacter Speaker => session.Speaker;

    /// <summary>请求离开当前区域；实际换场延迟到按钮事件结束。</summary>
    internal void Travel() => travel();

    /// <summary>失败由窗口提示，可留在原处重试。</summary>
    internal void Submit(QuestCommand command) => session.Execute(command, store);
}
