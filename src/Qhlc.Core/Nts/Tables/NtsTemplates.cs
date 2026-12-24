using Qhlc.Core.Public;

namespace Qhlc.Core.Nts.Tables;

/// <summary>按启动时选定的资源根目录共享只读原表。测试或工具显式传入其他目录时独立读取。</summary>
public sealed class NtsTemplates
{
    private readonly string _root;
    private readonly Lazy<IReadOnlyList<ItemRecord>> _items;
    private readonly Lazy<IReadOnlyList<NpcRecord>> _npcs;

    private readonly Lazy<IReadOnlyList<SkillRecord>> _skills;
    private readonly Lazy<IReadOnlyList<SceneRecord>> _scenes;
    private readonly Lazy<WeapBodyTable> _weapons;

    private NtsTemplates(string root)
    {
        _root = Path.GetFullPath(root);
        _items = new(() => ItemTable.Load(_root));
        _npcs = new(() => NpcTable.Load(_root));
        _skills = new(() => SkillTable.Load(_root));
        _scenes = new(() => SceneTable.Load(_root));
        _weapons = new(() => WeapBodyTable.Load(_root));
    }

    /// <summary>剧情静态目录与游戏启动使用同一资源根，切换资源后需要重启。</summary>
    public static NtsTemplates Default { get; } = new(NtsPaths.ResolveAssetsRoot());

    /// <summary>地图、装备与界面按实际资源路径取模板，不跨目录复用。</summary>
    public static NtsTemplates For(string root) =>
        Path.GetFullPath(root) == Default._root ? Default : new NtsTemplates(root);

    public IReadOnlyList<SkillRecord> Skills => _skills.Value;
    public IReadOnlyList<SceneRecord> Scenes => _scenes.Value;
    public WeapBodyTable Weapons => _weapons.Value;
    public IReadOnlyList<ItemRecord> Items => _items.Value;
    public IReadOnlyList<NpcRecord> Npcs => _npcs.Value;
}
