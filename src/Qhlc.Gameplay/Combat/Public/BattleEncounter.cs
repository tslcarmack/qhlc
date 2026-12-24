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
    private readonly int? _duelId;
    /// <summary>只有完成招降结算后才有值，供战果展示。</summary>
    public CompanionProfile? Recruited { get; private set; }
    /// <summary>首次完成后可见的剧情战果，演练、撤离和失败均为零。</summary>
    public VictoryReward Reward { get; private set; }
    public Battle Battle { get; }
    public int AllyCount { get; }
    public int EnemyCount { get; }

    /// <summary>剧情可借用地图背包。指定单挑编号时，须为主角和未结识武将一对一。</summary>
    public BattleEncounter(Party party, IEnumerable<Character> enemies, IReadOnlyList<SkillRecord> skills,
        int[][] allySkills, int[][] enemySkills, bool unlockAll = false, PlayerInventory? bag = null,
        int? duelId = null, int rehearsalLevel = 1)
    {
        var available = skills.Select(row => row.Id).ToHashSet();
        _leader = party.Leader;
        var unlocked = unlockAll ? skills.Where(row => SkillCatalog.Default.Usage(row) is SkillUse.Active or SkillUse.Random)
            .Select(row => row.Id).ToArray() : null;
        var campaign = _leader.Growth;
        if (campaign != null && duelId == null &&
            !party.Allies.Select(a => a.Id).SequenceEqual(campaign.Companions.Deployed))
            throw new InvalidOperationException("出战队列与名册不一致");
        var bonded = campaign != null && duelId == null && party.Allies.Any(a =>
            CompanionProfile.All[a.Id].Element == campaign.Element);
        var allies = MapTeam(party.Members, 0, allySkills);
        var foes = MapTeam(enemies, 1, enemySkills);
        AllyCount = allies.Count;
        EnemyCount = foes.Count;
        if (duelId is int id && (_leader.Growth?.Companions.Eligible(id, RecruitRoute.Duel) != true ||
            AllyCount != 1 || EnemyCount != 1 || _characters[foes[0].Uid].Id != id))
            throw new InvalidOperationException("武将单挑条件不满足");
        _duelId = duelId;
        Battle = new Battle(allies, foes, skills, bag: _leader.Growth == null ? null : bag)
        {
            RivalUid = duelId.HasValue ? foes[0].Uid : null
        };

        List<BattleUnit> MapTeam(IEnumerable<Character> source, int team, int[][] loadouts)
        {
            if (loadouts.Length == 0) throw new ArgumentException("Missing team skill sets.", nameof(loadouts));
            var units = new List<BattleUnit>();
            foreach (var character in source)
            {
                var slot = units.Count;
                var leader = team == 0 && ReferenceEquals(character, party.Leader);
                IReadOnlyList<int> ids;
                var bonus = 0;
                if (team == 0 && campaign != null)
                {
                    ids = leader ? campaign.Loadout : CompanionProfile.All[character.Id].Skills;
                    foreach (var skill in ids)
                        if (!available.Contains(skill)) throw new InvalidDataException($"缺少出战技能 {skill}");
                    if (bonded && (leader || CompanionProfile.All[character.Id].Element == campaign.Element))
                        bonus = CompanionRoster.BondBonus;
                }
                else ids = team == 0 && unlocked != null ? unlocked : loadouts[slot % loadouts.Length].Where(available.Contains).ToArray();
                var unit = BattleUnitMapper.From(character, team, slot, leader, ids, bonus,
                    team == 0 && unlocked != null && campaign == null ? rehearsalLevel : 1);
                _characters.Add(unit.Uid, character);
                units.Add(unit);
            }
            return units;
        }
    }

    /// <summary>按本场 UID 获取角色当前装备对应的外观图层。</summary>
    public AppearanceLayers AppearanceFor(int uid) => _characters[uid].GetAppearanceLayers();

    /// <summary>仅首次结算时回写己方血气、确认招降入册并发放胜利奖励。</summary>
    public BattleOutcome Complete()
    {
        if (_result != null) return _result;
        if (!Battle.IsFinished) throw new InvalidOperationException("The battle is still in progress.");
        var result = Battle.CreateOutcome();
        // Map opponents respawn. A defeated party must still be able to roam.
        foreach (var unit in result.Units.Where(u => u.Team == 0))
            _characters[unit.Uid].SetCurrentVitals(Math.Max(1, unit.Hp), unit.Sp);
        if (_duelId is int id && result is { WinnerTeam: 0, EndReason: "recruited" } &&
            _leader.Growth!.Companions.Recruit(id, RecruitRoute.Duel))
            Recruited = CompanionProfile.All[id];
        if (result.WinnerTeam == 0)
            Reward = _leader.RewardVictory(EnemyCount);
        return _result = result;
    }
}
