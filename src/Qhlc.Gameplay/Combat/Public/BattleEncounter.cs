using Qhlc.Core.Public;
using Qhlc.Inventory.Public;
using Qhlc.Player.Public;

namespace Qhlc.Combat.Public;

/// <summary>连接地图角色和战斗副本，按阵位分配技能，并在战斗结束后统一回写。</summary>
public sealed class BattleEncounter
{
    // 战斗 UID 对应的原角色，仅用于取得外观和战后同步。
    private readonly Dictionary<int, Character> _characters = new();
    // 首次结算的缓存，避免重复完成时覆盖地图上后续变化。
    private BattleOutcome? _result;
    private readonly PlayerCharacter _leader;
    /// <summary>首次完成后可见的剧情战果，演练、撤离和失败均为零。</summary>
    public VictoryReward Reward { get; private set; }
    public Battle Battle { get; }
    public int AllyCount { get; }
    public int EnemyCount { get; }

    /// <summary>只有剧情主角可以借用地图背包；演练即使传入背包也不接入。</summary>
    public BattleEncounter(Party party, IEnumerable<Character> enemies, IReadOnlyList<SkillRecord> skills,
        int[][] allySkills, int[][] enemySkills, bool unlockAll = false, PlayerInventory? bag = null)
    {
        var available = skills.Select(row => row.Id).ToHashSet();
        _leader = party.Leader;
        var unlocked = unlockAll ? skills.Where(row => SkillCatalog.Default.Usage(row) is SkillUse.Active or SkillUse.Random)
            .Select(row => row.Id).ToArray() : null;
        var allies = MapTeam(party.Members, 0, allySkills);
        var foes = MapTeam(enemies, 1, enemySkills);
        AllyCount = allies.Count;
        EnemyCount = foes.Count;
        Battle = new Battle(allies, foes, skills, bag: _leader.Growth == null ? null : bag);

        List<BattleUnit> MapTeam(IEnumerable<Character> source, int team, int[][] loadouts)
        {
            if (loadouts.Length == 0) throw new ArgumentException("Missing team skill sets.", nameof(loadouts));
            var units = new List<BattleUnit>();
            foreach (var character in source)
            {
                var slot = units.Count;
                var ids = character is PlayerCharacter { Growth: { } growth }
                    ? growth.Loadout.ToArray()
                    : team == 0 && unlocked != null ? unlocked : loadouts[slot % loadouts.Length].Where(available.Contains).ToArray();
                if (character is PlayerCharacter { Growth: not null })
                    foreach (var id in ids)
                        if (!available.Contains(id)) throw new InvalidDataException($"缺少出战技能 {id}");
                var unit = BattleUnitMapper.From(character, team, slot, team == 0 && ReferenceEquals(character, party.Leader), ids);
                _characters.Add(unit.Uid, character);
                units.Add(unit);
            }
            return units;
        }
    }

    /// <summary>按本场 UID 获取角色当前装备对应的外观图层。</summary>
    public AppearanceLayers AppearanceFor(int uid) => _characters[uid].GetAppearanceLayers();

    /// <summary>仅首次战斗结束时回写己方体力、能量并发放胜利奖励。</summary>
    public BattleOutcome Complete()
    {
        if (_result != null) return _result;
        if (!Battle.IsFinished) throw new InvalidOperationException("The battle is still in progress.");
        var result = Battle.CreateOutcome();
        // Map opponents respawn. A defeated party must still be able to roam.
        foreach (var unit in result.Units.Where(u => u.Team == 0))
            _characters[unit.Uid].SetCurrentVitals(Math.Max(1, unit.Hp), unit.Sp);
        if (result.WinnerTeam == 0)
            Reward = _leader.RewardVictory(EnemyCount);
        return _result = result;
    }
}
