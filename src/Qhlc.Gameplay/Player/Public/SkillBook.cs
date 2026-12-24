namespace Qhlc.Player.Public;

/// <summary>个人研习与配招快照。地图窗口只编辑副本，取消时直接丢弃。</summary>
public sealed class SkillBook
{
    private static SkillTree Tree => SkillTree.Default;
    private readonly Dictionary<int, int> _ranks;
    private readonly List<int> _equipped;
    private readonly HashSet<HeroElement> _known;
    private readonly int _starter;
    private readonly int _budget;
    public HeroElement Native { get; }
    public IReadOnlyDictionary<int, int> Ranks => _ranks.AsReadOnly();
    public IReadOnlyList<int> Equipped => _equipped.AsReadOnly();
    /// <summary>免费本命首阶不计费，其余每招仅初学使用本系或跨系倍率。</summary>
    public int Spent => _ranks.Sum(p =>
    {
        var node = Tree.Nodes[p.Key];
        return (p.Key == _starter ? 0 : node.Cost(Native, 0)) + (p.Value - 1) * node.RankUpPoints;
    });
    public int Remaining => _budget - Spent;

    /// <summary>根据角色预算及已结识的系别建立草稿。读档时同样检查每个已学节点。</summary>
    public SkillBook(HeroElement native, int budget, IEnumerable<HeroElement> known,
        IReadOnlyDictionary<int, int>? ranks = null, IReadOnlyList<int>? equipped = null)
    {
        if (!Enum.IsDefined(native) || budget < 0) throw new InvalidDataException("本命或点数预算无效");
        Native = native;
        _budget = budget;
        _known = [native, .. known];
        _starter = GrowthRules.Default.StarterSkills[native.ToString()];
        _ranks = ranks == null ? new() { [_starter] = 1 } : new(ranks);
        _equipped = equipped == null ? [_starter] : [.. equipped];
        if (!_ranks.ContainsKey(_starter) || _ranks.Any(p => !Tree.Nodes.TryGetValue(p.Key, out var node) ||
            p.Value < 1 || p.Value > node.MaxRank || !_known.Contains(node.Element) || !node.Ready(_ranks)) ||
            _equipped.Count < 1 || _equipped.Count > Tree.Slots || _equipped.Distinct().Count() != _equipped.Count ||
            _equipped.Any(id => !_ranks.ContainsKey(id)) || Remaining < 0)
            throw new InvalidDataException("研习、技能点或配招不合法");
    }

    /// <summary>只读询问研习条件，优先提示未开放系和前置，再判断点数。</summary>
    public StudyBlock Check(int id)
    {
        if (!Tree.Nodes.TryGetValue(id, out var node)) return StudyBlock.Unknown;
        if (!_known.Contains(node.Element)) return StudyBlock.Element;
        if (!node.Ready(_ranks)) return StudyBlock.Prerequisite;
        var rank = _ranks.GetValueOrDefault(id);
        if (rank >= node.MaxRank) return StudyBlock.Maximum;
        return Remaining < node.Cost(Native, rank) ? StudyBlock.Points : StudyBlock.None;
    }

    /// <summary>一次只升一阶；新招有空位时自动带入，满位不替换已有配招。</summary>
    public bool Study(int id)
    {
        if (Check(id) != StudyBlock.None) return false;
        var rank = _ranks.GetValueOrDefault(id);
        _ranks[id] = rank + 1;
        if (rank == 0 && _equipped.Count < Tree.Slots) _equipped.Add(id);
        return true;
    }

    /// <summary>切换一招的出战状态，至少保留一招。</summary>
    public bool Toggle(int id)
    {
        if (!_ranks.ContainsKey(id)) return false;
        if (_equipped.Contains(id)) return _equipped.Count > 1 && _equipped.Remove(id);
        if (_equipped.Count >= Tree.Slots) return false;
        _equipped.Add(id);
        return true;
    }

    /// <summary>返还全部实际投入，保留免费本命一阶和系别关系。</summary>
    public void Reset()
    {
        _ranks.Clear();
        _ranks.Add(_starter, 1);
        _equipped.Clear();
        _equipped.Add(_starter);
    }
}

/// <summary>研习阻止原因，供窗口展示和规则测试。</summary>
public enum StudyBlock { None, Unknown, Element, Prerequisite, Maximum, Points }
