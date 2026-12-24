using Godot;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Game;

/// <summary>行囊与武备共享同一张地图内的物品贴图。外部图缺失时保留文本入口。</summary>
internal sealed class ItemIcons(string assetsRoot, Func<IReadOnlyList<ItemRecord>?> readRows)
{
    private readonly Lazy<IReadOnlyList<ItemRecord>?> _rows = new(readRows);
    private readonly Lazy<ItemIconResolver> _icons = new(() => new ItemIconResolver(assetsRoot));
    private readonly Dictionary<int, ImageTexture> _cache = [];

    internal ImageTexture? Get(int itemId)
    {
        if (_cache.TryGetValue(itemId, out var texture)) return texture;
        if (_rows.Value is not { } rows || !ItemTable.TryGet(rows, itemId, out var row)
            || !_icons.Value.TryDecode(row.IconId, out var raster))
            return null;
        using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
        return _cache[itemId] = ImageTexture.CreateFromImage(image);
    }
}
