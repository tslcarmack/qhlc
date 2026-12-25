using Qhlc.Inventory.Public;

namespace Qhlc.Player.Public;

/// <summary>玩家控制的地图角色，供移动和队伍逻辑使用。</summary>
public sealed class PlayerCharacter : Character
{
    public PlayerCharacter(int id, string name, int bodyBlockId, CharacterStats baseStats, IEquipCatalog catalog)
        : base(id, name, bodyBlockId, baseStats, catalog) { }

    /// <summary>演练角色不参与剧情进度。</summary>
    public HeroGrowth? Growth { get; }

    /// <summary>仅地图剧情角色可从行囊服药。战斗期间改由回合引擎修改单位副本。</summary>
    public Recovery UseMedicine(PlayerInventory bag, int id)
    {
        if (Growth == null) return default;
        var s = EffectiveStats();
        var change = Medicine.Consume(bag, id, s.Hp, s.MaxHp, s.Sp, s.MaxSp);
        if (change != default) SetCurrentVitals(s.Hp + change.Hp, s.Sp + change.Sp);
        return change;
    }

    /// <summary>建立独立于 NPC 范本属性的剧情角色，外观仍使用可合成的身体块。</summary>
    public PlayerCharacter(int id, string name, int bodyBlockId, HeroGrowth growth, IEquipCatalog catalog)
        : base(id, name, bodyBlockId, growth.Stats(growth.Spent), catalog)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 10 || name.Any(char.IsControl))
            throw new InvalidDataException("姓名需要 1 至 10 个字符");
        Growth = growth;
    }

    /// <summary>传入确认后的累计点数，预览时保留当前损血与 SP 消耗量。</summary>
    public CharacterStats Preview(StatPoints proposed)
    {
        if (Growth == null || !Growth.CanSpend(proposed)) throw new ArgumentOutOfRangeException(nameof(proposed));
        return WithEquipment(WithCurrentVitals(Growth.Stats(proposed)));
    }

    /// <summary>原子确认整批加点。拒绝透支和撤回已经确认的点数。</summary>
    public bool TryAllocate(StatPoints proposed)
    {
        if (Growth == null || !Growth.CanSpend(proposed)) return false;
        BaseStats = WithCurrentVitals(Growth.Stats(proposed));
        Growth.Commit(proposed);
        return true;
    }

    private CharacterStats WithCurrentVitals(CharacterStats proposed) => proposed with
    {
        Hp = BaseStats.Hp == 0 ? 0 : BaseStats.Hp + proposed.MaxHp - BaseStats.MaxHp,
        Sp = BaseStats.Sp + proposed.MaxSp - BaseStats.MaxSp
    };

    /// <summary>仅由战斗完成入口在胜利时调用。升级回满体力和能量。</summary>
    public VictoryReward RewardVictory(int enemies)
    {
        if (Growth == null) return default;
        return ApplyReward(Growth.Win(enemies));
    }

    /// <summary>任务复命时沿用升级后的血气规则，不伪造胜场。</summary>
    public VictoryReward RewardStory(int experience) => Growth == null ? default : ApplyReward(Growth.GainExperience(experience));

    private VictoryReward ApplyReward(VictoryReward reward)
    {
        if (reward.Levels > 0)
        {
            BaseStats = Growth!.Stats(Growth.Spent);
            SetCurrentVitals(EffectiveStats().MaxHp, BaseStats.MaxSp);
        }
        return reward;
    }
}
