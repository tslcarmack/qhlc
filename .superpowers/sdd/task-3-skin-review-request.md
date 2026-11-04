# Review Task 3
# Task 3 Report: SkinWindow + SkinButton

## 状态

**完成** — `dotnet build Qhlc.Game.csproj -c Debug` 0 错误；Login 未改（Task 4）。

## 交付物

| 文件 | 说明 |
|---|---|
| `scenes/ui/SkinWindow.cs` | 标题栏拖动（父本地坐标 + `SkinUiMath.ClampPosition`）、关闭、`Closed` 信号、`_Input` 延续拖出标题栏 |
| `scenes/ui/SkinWindow.tscn` | Background / TitleBarHit / CloseButton / Content 节点树 |
| `scenes/ui/SkinButton.cs` | 纵向切片；主题 override `normal` / `hover` / `pressed` |
| `Qhlc.Game.csproj` | Compile 上述脚本 |

## 验证

```text
dotnet build Qhlc.Game.csproj -c Debug
→ 已成功生成，0 错误
```

## 依赖

- `Qhlc.Core.Public.SkinUiMath`（Task 2 / commit 1d26775）

## Commit

`feat(ui): SkinWindow drag/close and SkinButton strip styles`

## 变更单

`CHG-0007`（scope 含 `ui`）

## 后续 / 注意

- Task 4：Login 迁到 SkinWindow；CloseButton 可换 `SkinButton`。
- `TitleBarHit` 高度在 `_Ready` 与 tscn 默认 28px 应对齐；全屏壳可关 `EnableDrag` / `EnableClose`。
- 未跑 `check_all.ps1`（Task 3 范围仅 Game 场景脚本）。

Commit 12278c2. Login must be untouched.
