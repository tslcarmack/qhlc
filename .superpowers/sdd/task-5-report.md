# Task 5 Report: JMA weapon block override

## Status

**Complete** — `NtsJmaWeaponOverrideTests` (TEST-0009) + equip integration; 7 TEST-0009 + full Release suite PASS.

## Changes

| File | Notes |
|------|--------|
| `NtsJma.cs` | `TrySynthesizeFrame` / `TryGetSeqFrameCount` + `weaponBlockId`; canvas cache key includes override; whitelist仍仅校验 body |
| `ActorAnimator.cs` | `GetAppearanceLayers()` → 传入 `WeaponBlockId`；帧数统计同步 |
| `NtsJmaWeaponOverrideTests.cs` | 1039 on 2000、与默认武器 raster 差异、装备后 `TryGetFrame` 变化 |

## Commit

`feat(core): synthesize JMA with weapon block override`

## Checks

- `scripts/check_all.ps1`：worktree 内部分文件 CRLF 导致 `dotnet format --verify-no-changes` 失败（非本任务 diff）；CHG-0009 `manual_review` 仍为未确认（需走图目视）。

## Next

Task 6+ / 走图验证 `ActorView.InvalidateAppearanceCache` 与换刀可见性。
