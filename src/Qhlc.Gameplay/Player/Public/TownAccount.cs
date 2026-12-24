using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>地图会话的铜钱与库存结算入口。当前区域来自会话，界面不可传入报价或奖励。</summary>
public sealed class TownAccount(PlayerCharacter hero, PlayerInventory bag, int area, Action persist)
{
    public int Area { get; } = area;
    public PlayerInventory Bag { get; } = bag;
    public HeroGrowth Growth { get; } = hero.Growth ?? throw new InvalidOperationException("演练无城镇账户");
    public CharacterStats Vitals => hero.EffectiveStats();

    /// <summary>按主角本人最新委托状态执行，拒绝过期操作。</summary>
    public void Execute(Faction id, FactionAction action) => Growth.Factions.Execute(this, id, action);

    /// <summary>正数入账，负数扣除。只在单线程地图安全点同步写盘，失败恢复钱、物和血气。</summary>
    internal void Settle(int coins, int item = 0, int count = 0, bool rest = false)
    {
        var before = Vitals;
        Growth.ChangeCoins(coins);
        var changed = false;
        try
        {
            if (count != 0)
            {
                changed = count > 0 ? Bag.TryAdd(item, count) : Bag.TryRemove(item, -count);
                if (!changed) throw new InvalidOperationException("物品不足或超过上限");
            }
            if (rest) hero.SetCurrentVitals(before.MaxHp, before.MaxSp);
            persist();
        }
        catch
        {
            if (changed && count < 0) Bag.TryAdd(item, -count);
            if (changed && count > 0) Bag.TryRemove(item, count);
            if (rest) hero.SetCurrentVitals(before.Hp, before.Sp);
            Growth.ChangeCoins(-coins);
            throw;
        }
    }
}
