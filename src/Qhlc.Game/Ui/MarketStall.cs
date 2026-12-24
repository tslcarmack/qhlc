using Godot;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;
using Qhlc.World.Public;
using static Qhlc.Game.JadeUi;

namespace Qhlc.Game;

/// <summary>药铺、军需营和客栈共用的订单预览。切换场所重置数量，余额与库存取实时值。</summary>
internal sealed class MarketStall
{
    private static MarketCatalog Catalog => MarketCatalog.Default;
    private readonly TownAccount _account;
    private readonly TownMarket _market;
    private readonly Action<ResidentRole, Action, string> _commit;
    private readonly Action<string> _message;
    private readonly Control _goods;
    private readonly Button _buy, _sell, _less, _more, _submit;
    private readonly Label _quantity, _title, _detail, _summary;
    private readonly Control _scene;
    private readonly HeroFigure _portrait;
    private readonly Label _name;
    private readonly string _assets;
    private readonly Dictionary<int, (Button Button, Label Count)> _items = [];
    private MarketItem _selected = Catalog.Stock[0];
    private MarketAction _mode;
    private int _amount;
    private MarketOrder Order => _mode == MarketAction.Rest ? new(_mode) : new(_mode, _selected.Item, _amount);
    internal Control Root { get; } = new() { Name = "MarketStall", Position = new(34, 144), Size = new(652, 276) };

    internal MarketStall(Control sheet, TownAccount account, string assets, TownMarket market, ItemIcons icons,
        Action<ResidentRole, Action, string> commit, Action<string> message)
    {
        _account = account;
        _market = market;
        _commit = commit;
        _message = message;
        sheet.AddChild(Root);
        _goods = new Control { Size = Root.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        Root.AddChild(_goods);
        _buy = JadeUi.Action(_goods, "BuyMode", "购入", 0, 0, 137, () => SetMode(MarketAction.Buy));
        _sell = JadeUi.Action(_goods, "SellMode", "出售", 140, 0, 137, () => SetMode(MarketAction.Sell));
        foreach (var row in Catalog.Stock)
        {
            var button = JadeUi.Action(_goods, $"Goods{row.Item}", "", 0, 58 + 95 * _items.Count, 276, () =>
            {
                _selected = row;
                SetAmount(1);
            }, Ink, 80);
            var icon = Motif(button, "bag", 32, 17, 46, 46);
            icon.Texture = icons.Get(row.Item) ?? Art("bag");
            icon.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
            Text(button, row.Medicine.Name, 92, 9, 150, 20, Gold);
            _items.Add(row.Item, (button, Text(button, "", 92, 39, 160, 16)));
        }
        _less = JadeUi.Action(_goods, "TradeLess", "−", 330, 118, 40, () => SetAmount(_amount - 1));
        _more = JadeUi.Action(_goods, "TradeMore", "+", 549, 118, 40, () => SetAmount(_amount + 1));
        _quantity = Text(_goods, "", 376, 119, 167, 21, Gold, centered: true);
        _scene = new Control { Size = new(280, 270), MouseFilter = Control.MouseFilterEnum.Ignore };
        Root.AddChild(_scene);
        _assets = assets;
        _portrait = new HeroFigure(_scene, 51, 8, 176);
        _name = Text(_scene, "", 0, 199, 280, 26, Gold, true, true);
        _title = Text(Root, "", 324, 4, 327, 27, Gold, true);
        _detail = Text(Root, "", 326, 47, 322, 17);
        _detail.Size = new(322, 65);
        _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detail.VerticalAlignment = VerticalAlignment.Top;
        _summary = Text(Root, "", 326, 168, 326, 18, Gold);
        _summary.Name = "TradeSummary";
        _submit = JadeUi.Action(Root, "SubmitOrder", "", 320, 218, 266, Submit);
    }

    internal void Open(bool inn, NpcCharacter host)
    {
        _name.Text = host.Name;
        _portrait.Refresh(_assets, host);
        _selected = Catalog.Stock[0];
        SetMode(inn ? MarketAction.Rest : MarketAction.Buy);
    }

    private void SetMode(MarketAction mode)
    {
        _mode = mode;
        SetAmount(1);
    }

    private void SetAmount(int count)
    {
        _amount = Math.Clamp(count, 1, Catalog.BatchLimit);
        Refresh();
    }

    /// <summary>每次预览与成交后刷新，锁营时不暴露可操作的货架。</summary>
    internal void Refresh()
    {
        var rest = _mode == MarketAction.Rest;
        _goods.Visible = !rest && _market.CanEnter;
        _scene.Visible = !_goods.Visible;
        _submit.Visible = _market.CanEnter;
        if (!_market.CanEnter)
        {
            _title.Text = "关门验印";
            _detail.Text = "营中所储皆为军需。请先在涿郡为一方立功，复命投效后再来。";
            _summary.Text = "尚无通行印";
            _message("关外雪深，往来涿郡的驿道仍可通行。");
            return;
        }

        var quote = _market.Quote(Order);
        var buying = _mode == MarketAction.Buy;
        Style(_buy, buying ? Jade : Ink);
        Style(_sell, buying ? Ink : Jade);
        foreach (var (item, row) in _items)
        {
            Style(row.Button, item == _selected.Item ? Jade : Ink);
            row.Count.Text = $"持有  {_account.Bag.CountOf(item)}";
        }
        _quantity.Text = $"数量  {_amount}";
        _less.Disabled = _amount <= 1;
        _more.Disabled = _amount >= Catalog.BatchLimit;
        var medicine = _selected.Medicine;
        var s = _account.Vitals;
        _title.Text = rest ? "一宿清梦" : medicine.Name;
        _detail.Text = rest ? $"生命  {s.Hp} / {s.MaxHp}    气力  {s.Sp} / {s.MaxSp}\n歇息一夜，生命与气力回满。" :
            $"恢复{(medicine.Hp > 0 ? $"生命 {medicine.Hp}" : $"气力 {medicine.Sp}")}\n单价  {quote.UnitPrice} 铜" +
            (buying && quote.UnitPrice < _selected.Buy ? $"    军需原价 {_selected.Buy} 铜" : "");
        var amount = $"{(quote.Coins > 0 ? "收入" : "花费")} {Math.Abs(quote.Coins)} 铜";
        _summary.Text = quote.Allowed ? $"{amount}    余 {_account.Growth.Coins + quote.Coins} 铜" : amount;
        _submit.Text = rest ? "投宿一夜" : buying ? "确认购入" : "确认出售";
        _submit.Disabled = !quote.Allowed;
        _message(quote.Refusal);
    }

    private void Submit()
    {
        var order = Order;
        var receipt = _market.Quote(order);
        var label = _mode == MarketAction.Rest ? "生命与气力已恢复" : $"{_selected.Medicine.Name} ×{_amount}";
        _commit(_mode == MarketAction.Rest ? ResidentRole.Inn : ResidentRole.Trade,
            () => _market.Execute(order), $"{label}    铜钱 {receipt.Coins:+0;-0;0}");
    }
}
