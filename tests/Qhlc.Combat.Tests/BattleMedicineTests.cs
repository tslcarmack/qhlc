using Qhlc.Combat.Public;
using Qhlc.Inventory.Public;

namespace Qhlc.Combat.Tests;

/// <summary>验证行囊的回合所有权与实际扣减时机。</summary>
[Trait("TraceId", "TEST-0016")]
public sealed class BattleMedicineTests
{
    private static readonly int Tonic = Medicine.All.First(m => m.Sp > 0).Id;
    private static readonly BattleAction Drink = new(1, BattleActionKind.Medicine, ItemId: Tonic);

    private static Battle Open(PlayerInventory? bag)
    {
        var hero = BattleUnit.Create(1, "子衡", agi: 30, leader: true, sp: 43);
        var enemy = BattleUnit.Create(2, "流寇", team: 1);
        var battle = new Battle([hero], [enemy], [], bag: bag);
        battle.BeginInteractiveRound();
        return battle;
    }

    [Fact]
    public void RepeatedPreviewAndCancelCostNothingAndConfirmConsumesOneTurn()
    {
        var bag = new PlayerInventory([Tonic, Tonic]);
        var battle = Open(bag);
        Assert.Equal(7, Assert.Single(battle.Medicines()).Preview.Sp);
        Assert.Equal(2, Assert.Single(battle.Medicines()).Count);
        Assert.Equal(43, battle.CurrentActor!.Sp);
        var hit = Assert.Single(battle.ExecuteAction(Drink, new(1)).Hits);
        Assert.Equal((1, 0, 7, HitKind.Sp), (hit.Target, hit.Amount, hit.SpDelta, hit.Kind));
        Assert.Equal(50, battle.Units[0].Sp);
        Assert.Equal(2, battle.CurrentActor!.Uid);
        Assert.False(battle.CanOpenBag);
        Assert.Throws<InvalidOperationException>(() => battle.ExecuteAction(Drink, new(1)));
        Assert.Equal(1, bag.CountOf(Tonic));
    }

    [Fact]
    public void MissingStockWrongTargetOrFullHpNeverConsumesAction()
    {
        var heal = Medicine.All.First(m => m.Hp > 0).Id;
        var bag = new PlayerInventory([Tonic, heal]);
        var battle = Open(bag);
        Assert.Empty(battle.ExecuteAction(Drink with { Targets = [2] }, new(2)).Hits);
        Assert.Empty(battle.ExecuteAction(Drink with { ItemId = heal }, new(2)).Hits);
        Assert.Equal(1, bag.CountOf(heal));
        Assert.True(bag.TryRemove(Tonic));
        Assert.Empty(battle.ExecuteAction(Drink, new(2)).Hits);
        Assert.Equal(1, battle.CurrentActor!.Uid);
        Assert.Equal(43, battle.CurrentActor.Sp);
        Assert.False(Open(null).CanOpenBag);
    }

    [Fact]
    public void StunSkipsTurnWithoutUsingMedicine()
    {
        var bag = new PlayerInventory([Tonic]);
        var battle = Open(bag);
        battle.CurrentActor!.Statuses[BattleStatus.Stun] = 2;
        Assert.False(battle.CanOpenBag);
        Assert.Empty(battle.ExecuteAction(Drink, new(1)).Hits);
        Assert.Equal(2, battle.CurrentActor!.Uid);
        Assert.Equal(1, bag.CountOf(Tonic));
    }
}
