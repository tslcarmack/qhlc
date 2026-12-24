using Godot;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.World.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>四家旗印、声望与军令。只展示本人的可行操作，提交时由 FactionOffice 再核对。</summary>
internal sealed class FactionBoard
{
    private static FactionRules Rules => FactionRules.Default;
    private readonly TownAccount _account;
    private FactionOffice Office => _account.Growth.Factions;
    private readonly Action<Action, string> _commit;
    private readonly Action<string, Action> _confirm;
    private readonly Action<string> _message;
    private readonly Dictionary<Faction, (Button Flag, Label Rank, Label State)> _flags = [];
    private readonly Label _title, _story, _target, _reward, _benefit;
    private readonly Button _action, _withdraw;
    private FactionProfile _selected = Rules.Houses[0];
    private FactionAction _command;
    internal Control Root { get; } = new() { Name = "FactionBoard", Position = new(34, 144), Size = new(652, 276) };

    internal FactionBoard(Control sheet, TownAccount account, Action<Action, string> commit,
        Action<string, Action> confirm, Action<string> message)
    {
        _account = account;
        _commit = commit;
        _confirm = confirm;
        _message = message;
        sheet.AddChild(Root);
        foreach (var house in Rules.Houses) AddBanner(house, _flags.Count);
        _title = Text(Root, "", 321, 1, 325, 26, Gold, true);
        _story = Text(Root, "", 322, 44, 324, 17);
        _story.Size = new(324, 72);
        _story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.VerticalAlignment = VerticalAlignment.Top;
        _target = Text(Root, "", 322, 117, 329, 17, Gold);
        _target.Name = "FactionGoal";
        _reward = Text(Root, "", 322, 147, 329, 16);
        _benefit = Text(Root, "", 322, 177, 329, 16, Muted);
        _action = JadeUi.Action(Root, "FactionAction", "", 315, 220, 166, Submit);
        _withdraw = JadeUi.Action(Root, "WithdrawOrder", "撤回", 498, 220, 148,
            () => Apply(FactionAction.Withdraw), Ink);
    }

    private void AddBanner(FactionProfile house, int index)
    {
        var button = JadeUi.Action(Root, "Flag" + house.Id, "", index * 76, 6, 69, () =>
        {
            _selected = house;
            Refresh();
        }, Ink, 252);
        var color = house.Id switch
        {
            Faction.Wei => "314268",
            Faction.Shu => "673951",
            Faction.Wu => "803729",
            _ => "45513a"
        };
        var cloth = new Polygon2D
        {
            Polygon = [new(4, 10), new(65, 10), new(65, 167), new(34, 144), new(4, 167)],
            Color = new Color(color)
        };
        button.AddChild(cloth);
        Rule(button, 2, 9, 65, Gold, 3);
        Rule(button, 9, 16, 51, "e8c58790");
        Motif(button, "dial", 6, 48, 57, 57, "f9da8950");
        Text(button, house.Name, 0, 54, 69, house.Name.Length > 1 ? 25 : 35, Ivory, true, true);
        Text(button, "声望", 0, 164, 69, 15, Muted, centered: true);
        var rank = Text(button, "", 0, 186, 69, 20, Gold, centered: true);
        var state = Text(button, "", 0, 218, 69, 15, Ivory, centered: true);
        _flags.Add(house.Id, (button, rank, state));
    }

    internal void SelectCurrent() => _selected = Office.Current ?? Office.Patron ?? Rules.Houses[0];
    internal void FocusAction() => _action.GrabFocus();

    /// <summary>改变旗印、接令或回城后重建显示；未选定的其他三家仍可查阅。</summary>
    internal void Refresh()
    {
        var progress = Office.Progress;
        foreach (var (key, flag) in _flags)
        {
            Style(flag.Flag, key == _selected.Id ? Red : Ink);
            flag.Rank.Text = Office.Reputation(key).ToString();
            flag.State.Text = progress.Allegiance == key ? "效力中" : progress.Active == key ?
                progress.Ready ? "待复命" : "进行中" : progress.Completed.Contains(key) ? "已完成" : "未接取";
        }
        var h = _selected;
        var item = Medicine.All.Single(m => m.Id == h.DiscountItem);
        _title.Text = h.Title;
        _story.Text = h.Story;
        _target.Text = progress.Completed.Contains(h.Id) ? "军令已结清" :
            progress.Active == h.Id && progress.Ready ? "回涿郡复命" : $"{CampaignRegion.Get(h.Area).Name} · {h.Target}";
        _reward.Text = $"酬金 {h.Pay} 铜    声望 +{h.Rank}    投效 +{Rules.OathRank}";
        _benefit.Text = $"军需营 · {item.Name}每份省 {h.Discount} 铜";
        _command = progress.Completed.Contains(h.Id) ? FactionAction.Pledge :
            progress.Active != h.Id ? FactionAction.Accept : progress.Ready ? FactionAction.Report : FactionAction.Supply;
        _action.Text = Office.Patron != null ? progress.Allegiance == h.Id ? "已投效" : "已封榜" : _command switch
        {
            FactionAction.Pledge => "投效" + h.Name,
            FactionAction.Accept => "接下军令",
            FactionAction.Report => "复命领赏",
            _ => h.Patrol ? "待讨伐" : "交付物资"
        };
        _action.Disabled = !Office.Allows(h.Id, _command, _account.Area, _account.Bag);
        _withdraw.Visible = Office.Allows(h.Id, FactionAction.Withdraw, _account.Area, _account.Bag);
        _message(Office.HasPass ? $"通行印 · {Office.Patron!.Name}    卢龙口军需营已开放" :
            Office.Current != null && progress.Active != h.Id ? $"另有军令在身：{Office.Current.Title}" :
            progress.Active == h.Id && !progress.Ready && !h.Patrol ? $"行囊现有 {_account.Bag.CountOf(h.Item)} 份，请在指定地点交付" :
            $"涿郡接令与投效    本家声望达到 {Rules.PassRank} 且立誓，获军需营通行印");
    }

    private void Submit()
    {
        if (_command == FactionAction.Pledge)
            _confirm($"投效{_selected.Name}后，不能改投或再接其他势力的军令。已得声望保留，是否立誓？",
                () => Apply(FactionAction.Pledge));
        else Apply(_command);
    }

    private void Apply(FactionAction action)
    {
        var h = _selected;
        _commit(() => _account.Execute(h.Id, action), action switch
        {
            FactionAction.Report => $"复命 · 铜钱 +{h.Pay}    {h.Name}声望 +{h.Rank}",
            FactionAction.Pledge => $"已投效{h.Name}，取得卢龙口军需营通行印",
            FactionAction.Supply => "物资已交付，请回涿郡复命",
            FactionAction.Withdraw => "已撤回军令",
            _ => "已接令 · " + h.Title
        });
    }
}
