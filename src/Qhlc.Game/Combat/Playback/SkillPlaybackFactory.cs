namespace Qhlc.Game;

/// <summary>按表现编号创建每次施法的播放对象；只跨施法复用图帧和渲染节点。</summary>
internal sealed partial class SkillPlaybackFactory(string root)
{
    // Only the render node and decoded frames survive between casts.
    internal readonly ChargeFrames Charges = new(root);
    private ThrowStoneCart? _cart;
    internal ThrowStoneCart GetCart(BattleFxPlayer player)
    {
        if (_cart != null) return _cart;
        _cart = new ThrowStoneCart(root);
        player.AddChild(_cart.Sprite);
        return _cart;
    }
}
