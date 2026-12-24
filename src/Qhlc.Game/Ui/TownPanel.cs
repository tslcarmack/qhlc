using Godot;
using Qhlc.Player.Public;
using Qhlc.World.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>由近身对话打开单项服务，确认投效时保持原说话人与焦点。</summary>
internal sealed class TownPanel
{
    private readonly TownAccount _account;
    private readonly Control _veil;
    private readonly FactionBoard _board;
    private readonly MarketStall _stall;
    private readonly Button _close;
    private readonly Label _title, _host;
    private readonly QuestInteraction _source;
    private Resident? _resident;
    private readonly Label _coins, _notice;
    private readonly TownMarket _market;
    private readonly Action _refresh;
    private readonly Panel _sheet;
    private readonly Control _confirm;
    private readonly Button _cancel;
    private readonly Label _warning;
    private Action? _pending;
    internal bool Visible => _veil.Visible;

    internal TownPanel(Control parent, QuestInteraction source, string assets, ItemIcons icons, Action refresh, Action visibilityChanged)
    {
        _source = source;
        var account = source.Account;
        _account = account;
        _market = new(account);
        _refresh = refresh;
        _veil = Veil(parent);
        _veil.Name = "TownVeil";
        _sheet = Sheet(_veil, "TownPanel", new(720, 490));
        _sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        _title = Text(_sheet, "", 34, 20, 298, 34, Gold, true);
        _coins = Text(_sheet, "", 350, 28, 274, 19, Gold);
        _coins.HorizontalAlignment = HorizontalAlignment.Right;
        _coins.Name = "TownCoins";
        _close = JadeUi.Action(_sheet, "CloseTown", "×", 646, 26, 38, Back, Ink, 35);
        _close.TooltipText = "返回地图";
        _host = Text(_sheet, "", 36, 71, 648, 19);
        _host.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _host.Size = new(648, 52);
        Rule(_sheet, 34, 128, 652);
        _notice = Text(_sheet, "", 36, 428, 648, 17, Gold);
        _notice.Name = "TownNotice";
        _board = new FactionBoard(_sheet, account, (submit, message) => Commit(ResidentRole.Office, submit, message), Confirm, Message);
        _stall = new MarketStall(_sheet, account, assets, _market, icons, Commit, Message);

        _confirm = Veil(_veil);
        var box = Sheet(_confirm, "PledgePrompt", new(510, 226));
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);
        Text(box, "落印为誓", 38, 22, 410, 30, Gold, true);
        _warning = Text(box, "", 38, 72, 434);
        _warning.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _warning.Size = new(434, 64);
        JadeUi.Action(box, "ConfirmPledge", "立誓投效", 48, 152, 171, () =>
        {
            var execute = _pending;
            Back();
            execute?.Invoke();
        });
        _cancel = JadeUi.Action(box, "CancelPledge", "再想想", 285, 152, 171, Back, Jade);
        _confirm.Hide();
        _veil.Hide();
        _veil.VisibilityChanged += visibilityChanged;
        UpdateAccount();
    }

    /// <summary>只能接续刚才的对话，服务之间不提供远程切换。</summary>
    internal void Open(Resident resident)
    {
        if (!_source.CanTalk(resident) || resident.Role == ResidentRole.Story) return;
        _resident = resident;
        var office = resident.Role == ResidentRole.Office;
        var inn = resident.Role == ResidentRole.Inn;
        _title.Text = office ? "四方榜" : inn ? "客栈" : _market.InTown ? "药铺" : "军需营";
        _host.Text = $"{_source.Region.Name} · {resident.Name}    {resident.Greeting}";
        Message("");
        _board.Root.Visible = office;
        _stall.Root.Visible = !office;
        if (office)
        {
            _board.SelectCurrent();
            _board.Refresh();
        }
        else _stall.Open(inn, _source.Actor(resident));
        _veil.Show();
        _close.GrabFocus();
    }

    /// <summary>誓约确认优先取消，关闭主窗口后地图管理器归还入口焦点。</summary>
    internal void Back()
    {
        if (!_confirm.Visible) { _resident = null; _veil.Hide(); return; }
        _pending = null;
        _confirm.Hide();
        _sheet.Show();
        _board.FocusAction();
    }

    private void Confirm(string warning, Action execute)
    {
        _pending = execute;
        _warning.Text = warning;
        _sheet.Hide();
        _confirm.Show();
        _cancel.GrabFocus();
    }

    private void UpdateAccount()
    {
        var office = _account.Growth.Factions;
        _coins.Text = $"{office.Patron?.Name ?? "中立"}    铜钱  {_account.Growth.Coins}";
    }

    private void Message(string text) => _notice.Text = text;

    /// <summary>业务层写入成功后才刷新命盘和提示；存盘异常时保留窗口以便重试。</summary>
    private void Commit(ResidentRole role, Action submit, string success)
    {
        if (!Visible || _resident?.Role != role || !_source.CanTalk(_resident)) return;
        try { submit(); }
        catch (InvalidOperationException ex) { Message(ex.Message); return; }
        catch (Exception ex)
        {
            GD.PrintErr($"Town: {ex}");
            Message("写入失败，钱物和进度未变，请重试");
            return;
        }
        UpdateAccount();
        _refresh();
        if (_board.Root.Visible) _board.Refresh();
        else _stall.Refresh();
        Message(success);
    }
}
