using Godot;
using Qhlc.Dialogue.Public;
using Qhlc.Quest.Public;
using Qhlc.World.Public;

namespace Qhlc.Game;

/// <summary>复用行记与人物对白窗口展示序章、寻人分支和战后回响，不直接写入人物或存档。</summary>
internal sealed partial class QuestPanel
{
    /// <summary>地图人物、模态输入和焦点均就绪后才启动，续玩已完成的序章不会再弹出。</summary>
    internal void BeginOpening()
    {
        if (_source.Chapter.Stage != ChapterStage.Opening) return;
        var story = _source.Chapter.Story;
        _close.Text = "跳过序章";
        void Page(int index)
        {
            var page = story.Opening[index];
            Show(_log, page.Speaker, "序章", page.Text, $"{story.Title}    {index + 1} / {story.Opening.Length}");
            if (index + 1 == story.Opening.Length) Option(0, "走入涿郡", Close);
            else Option(0, "继续", () => Page(index + 1));
            _first.GrabFocus();
        }
        Page(0);
    }

    private void RefreshTracker()
    {
        _objective.Text = _source.Objective;
        _trackedTitle.Text = _source.Title;
        Changed?.Invoke();
    }

    private void ReadPage(Button origin, Resident resident, ChapterDialogue dialogue, int index)
    {
        var last = index + 1 == dialogue.Pages.Length;
        var reward = last && dialogue.Choices.Any(c => c.Action == ChapterAction.Report);
        var hint = reward ? $"寻人酬谢：经验 {_source.Chapter.Story.Experience}" : _source.Objective;
        Show(origin, resident.Name, _source.Title, dialogue.Pages[index], hint, portrait: true);
        if (!last)
        {
            Option(0, "继续", () => ReadPage(origin, resident, dialogue, index + 1));
            return;
        }
        for (var i = 0; i < dialogue.Choices.Length; i++)
        {
            var choice = dialogue.Choices[i];
            Option(i, choice.Label, () => AdvanceChapter(origin, resident, choice.Action));
        }
    }

    private void AdvanceChapter(Button origin, Resident resident, ChapterAction action)
    {
        try { _source.Submit(resident, action); }
        catch (Exception ex)
        {
            GD.PrintErr($"Chapter: {ex}");
            _hint.Text = ex is InvalidOperationException ? ex.Message : "保存失败，进度未变，请重试";
            return;
        }
        RefreshTracker();
        if (action == ChapterAction.Report)
        {
            Talk(origin, resident);
            _hint.Text = $"名册已补全 · 获得 {_source.Chapter.Story.Experience} 经验";
            return;
        }
        Close();
        if (!_source.Present(resident)) _log.GrabFocus();
        _notice(action == ChapterAction.Invite ? $"{resident.Name}已加入候补" : _source.Objective);
    }
}
