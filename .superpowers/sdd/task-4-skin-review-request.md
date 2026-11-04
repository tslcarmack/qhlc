# Review Task 4
# Task 4 Report: 登录壳接入 SkinWindow

**Status:** Done (code + build); Godot hand-test pending user.

## Changes

| File | Summary |
|------|---------|
| `scenes/ui/Login.tscn` | Root `LoginController`; `LoginShell` instances `SkinWindow.tscn` full-screen with `EnableDrag`/`EnableClose` false; `Background` → `res://assets/pic/STARTUP.bmp`; `Content/EnterButton` → `SkinButton` + `btn_001.bmp` strip. |
| `scenes/ui/LoginController.cs` | Wires `LoginShell/Content/EnterButton` → `EnterGame`; disables drag/close on shell; `NtsBmp` decode only when editor `Background.Texture` is null. |
| `GameMain.cs` | Unchanged — `MountLogin` still `Instantiate<LoginController>()` and `EnterGame`. |

## Build

```
dotnet build Qhlc.Game.csproj -c Debug
→ 0 errors, 0 warnings
```

## Godot hand-test (user)

1. Open `Login.tscn` — STARTUP background + skinned enter button visible in editor.
2. Run game — click「进入游戏」→ world roam.
3. (Optional) Set `EnableDrag=true` on `LoginShell` to verify drag.

## Concerns

- `SkinWindow._Ready` hides close from `EnableClose` at load; login sets flags in `.tscn` and `_Ready` (redundant but safe).
- Enter button layout offsets are inherited from old flat Login; may need visual tweak against STARTUP art.
- CHG-0007 `manual_review.confirmed` still false until hand-test.

## Commit

`feat(ui): Login uses SkinWindow template in editor`

Commit 4e42778.
