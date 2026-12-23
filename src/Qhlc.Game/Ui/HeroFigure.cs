using Godot;
using Qhlc.Player.Public;

namespace Qhlc.Game;

/// <summary>人物志与武备共用的正面立像。独立取帧，不改变地图角色的动作、朝向或装备。</summary>
internal sealed class HeroFigure
{
    private readonly TextureRect _portrait;

    internal HeroFigure(Control parent, int x, int y, int size)
    {
        JadeUi.Motif(parent, "dial", x, y, size, size, "e5c38275");
        _portrait = JadeUi.Motif(parent, "hero", x + 4, y + 4, size - 8, size - 8);
        _portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        _portrait.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
    }

    /// <summary>开窗或实装成功后刷新，合成失败时使用通用人物纹章，不保留上次穿戴。</summary>
    internal void Refresh(string assetsRoot, PlayerCharacter hero)
    {
        var actor = new ActorAnimator();
        actor.NotifyFacing(4);
        actor.Tick(0, hero);
        if (!actor.TryGetFrame(assetsRoot, hero, out var frame, out _, out _))
        {
            _portrait.Texture = JadeUi.Art("hero");
            return;
        }
        using var image = Image.CreateFromData(frame.Width, frame.Height, false, Image.Format.Rgba8, frame.Rgba);
        _portrait.Texture = ImageTexture.CreateFromImage(image);
    }
}
