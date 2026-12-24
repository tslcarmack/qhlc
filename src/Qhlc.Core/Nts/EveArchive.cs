using System.Buffers.Binary;
using System.Globalization;

namespace Qhlc.Core.Nts;

/// <summary>按目录文件名读取地图事件。条目头可能沿用模板图号，不能用来索引地图。</summary>
public sealed class EveArchive
{
    private readonly NtsArchive _archive;

    /// <summary>只索引目录，剧情组装时按开放地图读取条目。</summary>
    public EveArchive(string assetsRoot)
    {
        _archive = NtsArchive.Open(Path.Combine(NtsPaths.DataDirectory(assetsRoot), "eve.Emg"), directoryOnly: true);
        AreaIds = Array.AsReadOnly(_archive.EntryNames.Select(ParseName).ToArray());
    }

    /// <summary>包内地图编号，供资源检查遍历。</summary>
    public IReadOnlyList<int> AreaIds { get; }

    private static int ParseName(string name) =>
        name.EndsWith(".eve", StringComparison.OrdinalIgnoreCase) &&
        int.TryParse(name.AsSpan(0, name.Length - 4), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id : throw new InvalidDataException($"地图事件条目名无效：{name}");

    /// <summary>解析指定地图的触发区、脚本和换图表，不执行条件或剧情指令。</summary>
    public EveMap Read(int areaId)
    {
        if (!_archive.TryReadEntry($"{areaId}.eve", out var bytes))
            throw new InvalidDataException($"缺少地图事件 {areaId}.eve");
        try { return Parse(bytes); }
        catch (InvalidDataException ex) { throw new InvalidDataException($"{areaId}.eve: {ex.Message}", ex); }
    }

    /// <summary>按变长分节读取单张图。所有读取限定在本条目内，不探测相邻地图。</summary>
    public static EveMap Parse(ReadOnlySpan<byte> bytes)
    {
        var reader = new Cursor(bytes);
        reader.Take(103); // 模板编号及固定头
        var npcCount = reader.Int();
        if (npcCount < 0) throw new InvalidDataException("人物数量无效");
        for (var i = 0; i < npcCount; i++)
        {
            reader.Take(4);
            reader.Take(reader.Word());
            reader.Take(reader.Byte());
            reader.Take(88 + 8 * reader.Byte());
        }
        reader.Take(13 * reader.Word()); // 物件
        var triggers = new List<EveTrigger>();
        for (var n = reader.Word(); n > 0; n--)
        {
            var id = reader.Word();
            var scripts = reader.Take(reader.Word()).ToArray();
            if (id != triggers.Count + 1) throw new InvalidDataException("路口编号无效");
            triggers.Add(new(id, Array.AsReadOnly(scripts), reader.Int(), reader.Int(), reader.Int(), reader.Int(),
                reader.Byte(), reader.Word(), reader.Word()));
        }
        for (var n = reader.Word(); n > 0; n--) // 区域事件
        {
            reader.Take(2);
            reader.Take(reader.Word() + 17);
        }
        for (var n = reader.Word(); n > 0; n--) // 遭遇
        {
            reader.Take(4);
            reader.Take(3 + 5 * reader.Byte());
        }
        var targets = new Dictionary<int, EveDestination>();
        for (var n = reader.Word(); n > 0; n--)
        {
            var row = new EveDestination(reader.Word(), reader.Word(), reader.Word(), reader.Int(), reader.Int(), reader.Byte());
            reader.Take(24);
            if (!targets.TryAdd(row.Key, row)) throw new InvalidDataException("换图目标编号重复");
        }
        for (var n = reader.Word(); n > 0; n--) // 事件组
        {
            reader.Take(6);
            reader.Take(1 + 2 * reader.Byte());
        }
        var scriptsById = new Dictionary<int, IReadOnlyList<EveWarp>>();
        for (var n = reader.Word(); n > 0; n--)
        {
            var id = reader.Word();
            reader.Take(13);
            var warps = new List<EveWarp>();
            var branches = reader.Byte();
            for (var branch = 0; branch < branches; branch++)
            {
                reader.Take(22); // 条件数据，保留分支顺序，不把第一条指令当作默认出口
                var commands = reader.Byte();
                for (var index = 0; index < commands; index++)
                {
                    var cmd = reader.Take(14);
                    if (cmd[3] != 2 || cmd[4] != 7) continue;
                    var key = BinaryPrimitives.ReadUInt16LittleEndian(cmd[5..]);
                    if (!targets.TryGetValue(key, out var target)) throw new InvalidDataException($"未知换图目标 {key}");
                    warps.Add(new(id, branch, index, target));
                }
            }
            if (id is < 1 or > 255 || !scriptsById.TryAdd(id, warps.AsReadOnly()))
                throw new InvalidDataException($"事件编号无效或重复 {id}");
        }
        reader.Take(2); // 后续段头，未解释的尾段不参与换图
        if (triggers.Any(t => t.Events.Any(id => !scriptsById.ContainsKey(id))))
            throw new InvalidDataException("路口引用了未知事件");
        return new(triggers.AsReadOnly(), scriptsById.AsReadOnly(), targets.AsReadOnly());
    }

    /// <summary>小端游标，长度来自包内计数；先检查余量再切片。</summary>
    private ref struct Cursor(ReadOnlySpan<byte> data)
    {
        private ReadOnlySpan<byte> _rest = data;
        internal ReadOnlySpan<byte> Take(int count)
        {
            if ((uint)count > (uint)_rest.Length) throw new InvalidDataException("地图事件记录截断");
            var result = _rest[..count];
            _rest = _rest[count..];
            return result;
        }

        internal int Byte() => Take(1)[0];
        internal int Word() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2));
        internal int Int() => BinaryPrimitives.ReadInt32LittleEndian(Take(4));
    }
}

/// <summary>原始触发矩形为一基格，标记为像素，零标记不代表没有出口。</summary>
public sealed record EveTrigger(int Id, IReadOnlyList<byte> Events, int Column, int Row, int Width, int Height,
    int Kind, int MarkerX, int MarkerY);

/// <summary>目标表保留两个图号字段；两者不同时交由上层拒绝或另行解释。</summary>
public sealed record EveDestination(int Key, int MapA, int MapB, int Column, int Row, int Facing);

/// <summary>换图指令的事件号及零基分支、指令序号，供还原条件和排查错连。</summary>
public sealed record EveWarp(int EventId, int Branch, int Command, EveDestination Target);

/// <summary>单图事件索引。脚本号和目标键均独立于路口序号。</summary>
public sealed record EveMap(IReadOnlyList<EveTrigger> Triggers, IReadOnlyDictionary<int, IReadOnlyList<EveWarp>> Scripts,
    IReadOnlyDictionary<int, EveDestination> Destinations)
{
    /// <summary>按触发区引用顺序枚举所有换图指令，同目标的不同分支也保留。</summary>
    public IEnumerable<EveWarp> Warps(EveTrigger trigger) => trigger.Events.SelectMany(id => Scripts[id]);
}
