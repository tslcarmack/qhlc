using Qhlc.Core.Nts;
using Qhlc.Core.Public;

namespace Qhlc.Player.Public;

/// <summary>推进地图角色的待机和行走帧。己方按朝向及装备外观分层合成；<c>NpcBlockId&gt;0</c> 时播放 001 整图站立/行走帧。</summary>
public sealed class ActorAnimator
{
    private const float AnimFps = 8f;

    private int _animSeq;
    private int _animFrame;
    private int _animFrameCount = 1;
    private double _animClock;
    private int _walkFacingSeq = 4;

    private string? _assetsRoot;
    private int _bodyBlockId;
    private int _weaponBlockId;
    /// <summary>当前外观的 001 整图块；0 表示走玩家分层合成。</summary>
    private int _npcBlockId;

    private NtsRaster? _cachedRaster;
    private int _cachedOriginX;
    private int _cachedOriginY;
    /// <summary>缓存帧对应的整图块，避免 NPC 与玩家帧混用。</summary>
    private int _cachedNpcBlockId;
    private int _cachedBodyBlockId;
    private int _cachedWeaponBlockId;
    /// <summary>缓存帧是否来自 001 整图，供解码失败时沿用同一锚点约定。</summary>
    private bool _cachedUsedNpcWholeImage;

    public int FrameIndex => _animFrame;

    /// <summary>
    /// 最近一次取出或缓存的地图帧是否来自 001 整图。
    /// 地图视图据此选择 DrawOffset；整图失败回退分层时为 false，继续用 002 脚底约定。
    /// </summary>
    public bool LastFrameUsedNpcWholeImage { get; private set; }

    public void ForceFrameForTest(int frame) => _animFrame = frame;

    /// <summary>Clears synthesized frame cache after equip / appearance change.</summary>
    public void InvalidateAppearanceCache()
    {
        _cachedRaster = null;
        _bodyBlockId = 0;
        _weaponBlockId = 0;
        _npcBlockId = 0;
        _cachedNpcBlockId = 0;
        _cachedBodyBlockId = 0;
        _cachedWeaponBlockId = 0;
        _cachedUsedNpcWholeImage = false;
        LastFrameUsedNpcWholeImage = false;
        _animFrame = 0;
        _animClock = 0;
    }

    /// <summary>
    /// Updates sticky walk facing from a character facing slot 0–7 (screen +Y down).
    /// Does not advance the frame clock; call <see cref="Tick"/> for playback.
    /// </summary>
    public void NotifyFacing(int facingSlot)
    {
        var slot = Math.Clamp(facingSlot, 0, 7);
        var (dirX, dirY) = JmaFacing.OffsetVectors[slot];
        _walkFacingSeq = JmaFacing.StickWalkSeq(_walkFacingSeq, dirX, dirY);
    }

    public void Tick(double dt, Character c)
    {
        if (c.Behavior == BehaviorState.Walk)
            TickWalk(dt);
        else
            TickIdle(dt);
    }

    /// <summary>
    /// 取出当前地图帧。调用方为地图角色视图；须在 <see cref="Tick"/> 之后调用。
    /// <paramref name="c"/> 的 <c>NpcBlockId&gt;0</c> 时先解析地图整图槽并读取 001 帧；槽全部缺失时回退 <c>BodyBlockId</c> 分层合成。禁止把整图块送进分层合成。
    /// 单帧解码失败时保留上一帧。成功时写出光栅与绘制原点。
    /// </summary>
    public bool TryGetFrame(
        string assetsRoot,
        Character c,
        out NtsRaster raster,
        out int originX,
        out int originY)
    {
        var layers = c.GetAppearanceLayers();
        _assetsRoot = assetsRoot;
        _bodyBlockId = layers.BodyBlockId;
        _weaponBlockId = layers.WeaponBlockId;
        _npcBlockId = layers.NpcBlockId;

        if (_npcBlockId > 0)
        {
            // 首次 Tick 发生在资源根已知之前，这里补查 NPC 槽帧数，后续 Tick 才能推进待机。
            RefreshAnimFrameCount();
            if (TryGetNpcMapFrame(assetsRoot, out var npcRaster, out var npcOx, out var npcOy))
            {
                CacheFrame(npcRaster, npcOx, npcOy, usedNpcWholeImage: true);
                raster = npcRaster;
                originX = npcOx;
                originY = npcOy;
                return true;
            }

            if (NpcJmaPlayback.ResolveMapSequence(assetsRoot, _npcBlockId, _animSeq, out _))
            {
                // 槽已解析但单帧解码失败：保留上一帧，不隐藏角色，也不改走分层。
                return TryReturnCachedFrame(out raster, out originX, out originY);
            }
        }

        var blockId = _bodyBlockId;
        if (blockId <= 0
            || !NtsJma.TrySynthesizeFrame(
                assetsRoot,
                blockId,
                _animSeq,
                _animFrame,
                _weaponBlockId,
                out var synthesized,
                out var ox,
                out var oy))
        {
            return TryReturnCachedFrame(out raster, out originX, out originY);
        }

        CacheFrame(synthesized, ox, oy, usedNpcWholeImage: false);
        raster = synthesized;
        originX = ox;
        originY = oy;
        return true;
    }

    private void TickWalk(double dt) => AdvanceAnimation(_walkFacingSeq, dt);

    private void TickIdle(double dt)
    {
        var desiredSeq = JmaFacing.StandSeqForWalkSeq(_walkFacingSeq);
        AdvanceAnimation(desiredSeq, dt);
    }

    private void AdvanceAnimation(int desiredSeq, double delta)
    {
        if (desiredSeq != _animSeq)
        {
            var prevWalk = JmaFacing.IsWalkSeq(_animSeq);
            var nextWalk = JmaFacing.IsWalkSeq(desiredSeq);
            _animSeq = desiredSeq;
            RefreshAnimFrameCount();

            if (prevWalk != nextWalk || _animFrameCount <= 1)
            {
                _animFrame = 0;
                _animClock = 0;
            }
            else
                _animFrame %= Math.Max(1, _animFrameCount);

            return;
        }

        if (_animFrameCount <= 1)
            return;

        _animClock += delta;
        var frameDur = 1.0 / AnimFps;
        while (_animClock >= frameDur)
        {
            _animClock -= frameDur;
            _animFrame = (_animFrame + 1) % _animFrameCount;
        }
    }

    /// <summary>
    /// 按当前外观刷新循环帧数。NPC 走解析后的地图槽计数；玩家仍用分层 <c>TryGetSeqFrameCount</c>。
    /// 资源根未知或计数失败时帧数记为 1，避免除零。
    /// </summary>
    private void RefreshAnimFrameCount()
    {
        if (string.IsNullOrEmpty(_assetsRoot))
        {
            _animFrameCount = 1;
            return;
        }

        if (_npcBlockId > 0)
        {
            if (NpcJmaPlayback.ResolveMapSequence(_assetsRoot, _npcBlockId, _animSeq, out var npcSeq)
                && NtsJma.TryGetNpcSeqFrameCount(_assetsRoot, _npcBlockId, npcSeq, out var npcCount)
                && npcCount > 0)
            {
                _animFrameCount = npcCount;
                return;
            }

            // 整图槽全缺时回退身体分层计数，仍不得用 NpcBlockId 去查玩家白名单。
        }

        if (_bodyBlockId <= 0
            || !NtsJma.TryGetSeqFrameCount(_assetsRoot, _bodyBlockId, _animSeq, _weaponBlockId, out var count)
            || count <= 0)
        {
            _animFrameCount = 1;
            return;
        }

        _animFrameCount = count;
    }

    /// <summary>解析地图整图槽并读取当前帧。前置条件：<c>_npcBlockId&gt;0</c> 且资源根已设置。</summary>
    private bool TryGetNpcMapFrame(
        string assetsRoot, out NtsRaster raster, out int originX, out int originY)
    {
        raster = null!;
        originX = originY = 0;
        if (!NpcJmaPlayback.ResolveMapSequence(assetsRoot, _npcBlockId, _animSeq, out var sequence))
            return false;
        if (!NtsJma.TryGetNpcSeqFrameCount(assetsRoot, _npcBlockId, sequence, out var count) || count <= 0)
            return false;
        if (!NtsJma.TryReadArmedNpcFrame(assetsRoot, _npcBlockId, _weaponBlockId, sequence, _animFrame % count, out var frame))
            return false;

        raster = frame.Raster;
        originX = frame.OffsetX;
        originY = frame.OffsetY;
        return true;
    }

    private void CacheFrame(NtsRaster raster, int originX, int originY, bool usedNpcWholeImage)
    {
        _cachedRaster = raster;
        _cachedOriginX = originX;
        _cachedOriginY = originY;
        _cachedNpcBlockId = _npcBlockId;
        _cachedBodyBlockId = _bodyBlockId;
        _cachedWeaponBlockId = _weaponBlockId;
        _cachedUsedNpcWholeImage = usedNpcWholeImage;
        LastFrameUsedNpcWholeImage = usedNpcWholeImage;
    }

    /// <summary>缓存键含 <c>NpcBlockId</c>，外观不一致时不返回旧帧。</summary>
    private bool TryReturnCachedFrame(out NtsRaster raster, out int originX, out int originY)
    {
        if (_cachedRaster is not null
            && _cachedNpcBlockId == _npcBlockId
            && _cachedBodyBlockId == _bodyBlockId
            && _cachedWeaponBlockId == _weaponBlockId)
        {
            raster = _cachedRaster;
            originX = _cachedOriginX;
            originY = _cachedOriginY;
            LastFrameUsedNpcWholeImage = _cachedUsedNpcWholeImage;
            return false;
        }

        raster = null!;
        originX = originY = 0;
        return false;
    }
}
