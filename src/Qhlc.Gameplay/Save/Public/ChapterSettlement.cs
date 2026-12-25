using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.Quest.Public;

namespace Qhlc.Save.Public;

/// <summary>首章对话的同步存档边界。预先在独立角色上校验奖励，磁盘失败不污染当前状态。</summary>
public static class ChapterSettlement
{
    /// <summary>由地图会话提供最新快照；只提交原子保存成功的剧情事实。守灯战斗不通过本入口。</summary>
    public static ChapterJournal Commit(CampaignSave snapshot, PlayerCharacter hero, IEquipCatalog equipment,
        int residentId, ChapterAction action, Action<CampaignSave> persist)
    {
        var journal = snapshot.RestoreChapter();
        var beacon = snapshot.RestoreJournal().Progress;
        var stage = journal.PreviewSubmission(beacon.Stage, snapshot.AreaId, snapshot.X, snapshot.Y, residentId, action);
        var next = new ChapterJournal(stage, beacon.Stage);
        var save = snapshot with { Chapter = stage };
        if (action is not (ChapterAction.Report or ChapterAction.Invite))
        {
            persist(save);
            return next;
        }

        // 两次应用使用同一条确定性规则；候选副本只用于生成存档，实时角色只领一次。
        var (candidate, bag) = snapshot.Restore(hero.Id, hero.BodyBlockId, equipment);
        void Apply(PlayerCharacter recipient)
        {
            if (action == ChapterAction.Report) recipient.RewardStory(journal.Story.Experience);
            else if (!recipient.Growth!.Companions.Recruit(journal.Story.Officer, RecruitRoute.Invite))
                throw new InvalidOperationException("尚未达到邀约条件或已经同行");
        }
        Apply(candidate);
        persist(CampaignSave.Capture(snapshot.AreaId, candidate, bag, beacon) with { Chapter = stage });
        Apply(hero);
        return next;
    }
}
