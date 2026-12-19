using Qhlc.Core.Public;
using Qhlc.Player.Public;

namespace Qhlc.Combat.Public;

/// <summary>连接地图角色和战斗副本，按阵位分配技能，并在战斗结束后统一回写。</summary>
public sealed class BattleEncounter
{
    // 战斗 UID 对应的原角色，仅用于取得外观和战后同步。
    private readonly Dictionary<int, Character> _characters = new();
    // 首次结算的缓存，避免重复完成时覆盖地图上后续变化。
    private BattleOutcome? _result;
    public Battle Battle { get; }
    public int AllyCount { get; }
    public int EnemyCount { get; }

    public BattleEncounter(Party party, IEnumerable<Character> enemies, IReadOnlyList<SkillRecord> skills,
        int[][] allySkills, int[][] enemySkills, bool unlockAll = false)
    {
        var available = skills.Select(row => row.Id).ToHashSet();
        var unlocked = unlockAll ? skills.Where(row => SkillCatalog.Default.Usage(row) is SkillUse.Active or SkillUse.Random)
            .Select(row => row.Id).ToArray() : null;
        var allies = MapTeam(party.Members, 0, allySkills);
        var foes = MapTeam(enemies, 1, enemySkills);
        AllyCount = allies.Count;
        EnemyCount = foes.Count;
        Battle = new Battle(allies, foes, skills);

        List<BattleUnit> MapTeam(IEnumerable<Character> source, int team, int[][] loadouts)
        {
            if (loadouts.Length == 0) throw new ArgumentException("Missing team skill sets.", nameof(loadouts));
            var units = new List<BattleUnit>();
            foreach (var character in source)
            {
                var slot = units.Count;
                var ids = team == 0 && unlocked != null ? unlocked : loadouts[slot % loadouts.Length].Where(available.Contains).ToArray();
                var unit = BattleUnitMapper.From(character, team, slot, team == 0 && ReferenceEquals(character, party.Leader), ids);
                _characters.Add(unit.Uid, character);
                units.Add(unit);
            }
            return units;
        }
    }

    /// <summary>按本场 UID 获取角色当前装备对应的外观图层。</summary>
    public AppearanceLayers AppearanceFor(int uid) => _characters[uid].GetAppearanceLayers();

    /// <summary>仅在战斗结束后回写己方 HP 和 SP，最低保留一点生命供地图移动。</summary>
    public BattleOutcome Complete()
    {
        if (_result != null) return _result;
        if (!Battle.IsFinished) throw new InvalidOperationException("The battle is still in progress.");
        var result = Battle.CreateOutcome();
        // Map opponents respawn. A defeated party must still be able to roam.
        foreach (var unit in result.Units.Where(u => u.Team == 0))
            _characters[unit.Uid].SetCurrentVitals(Math.Max(1, unit.Hp), unit.Sp);
        return _result = result;
    }
}
