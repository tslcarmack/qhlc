namespace Qhlc.Player.Public;

/// <summary>主角的武将名册。结识永久开放所属系别，出战顺序独立保存，队长不占伙伴名额。</summary>
public sealed class CompanionRoster
{
    public const int Capacity = 4;
    /// <summary>同本命武将出战时，主角与该武将各自在本场增加的攻击和知力。</summary>
    public const int BondBonus = 3;
    private readonly List<int> _known;
    private readonly HeroGrowth _hero;
    public IReadOnlyList<int> Known => _known.AsReadOnly();
    public IReadOnlyList<int> Deployed { get; private set; } = Array.Empty<int>();
    internal IEnumerable<HeroElement> Elements => _known.Select(id => CompanionProfile.All[id].Element);

    internal CompanionRoster(HeroGrowth hero, IEnumerable<int> known, IReadOnlyList<int> deployed)
    {
        _hero = hero;
        _known = [.. known];
        if (_known.Distinct().Count() != _known.Count ||
            _known.Any(id => !CompanionProfile.All.TryGetValue(id, out var p) || p.Level > hero.Level) ||
            !TryDeploy(deployed))
            throw new InvalidDataException("武将名册或出战顺序无效");
    }

    /// <summary>地图邀约、单挑发起和结算前共用同一资格检查。</summary>
    public bool Eligible(int id, RecruitRoute route) => CompanionProfile.All.TryGetValue(id, out var p)
        && p.Route == route && p.Level <= _hero.Level && !_known.Contains(id);

    /// <summary>地图确认邀约或战斗招降结算时调用；新伙伴先进入候补，不顶替已有队员。</summary>
    public bool Recruit(int id, RecruitRoute route)
    {
        if (!Eligible(id, route)) return false;
        _known.Add(id);
        return true;
    }

    /// <summary>按候选阵序一次性更新全部出战位；未知、重复、同系或超员均不改原队。</summary>
    public bool TryDeploy(IReadOnlyList<int> ids)
    {
        if (ids.Count > Capacity || ids.Any(id => !_known.Contains(id)) ||
            ids.Select(id => CompanionProfile.All[id].Element).Distinct().Count() != ids.Count) return false;
        Deployed = Array.AsReadOnly(ids.ToArray());
        return true;
    }
}
