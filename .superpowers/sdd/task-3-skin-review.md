# Task 3 Review: SkinWindow + SkinButton

**Verdict:** `APPROVED_WITH_NOTES`  
**Commit:** `12278c2` (`feat(ui): SkinWindow drag/close and SkinButton strip styles`)  
**Reviewer scope:** 对照 task-3-skin-brief / review-request；核对拖动/关闭/置顶、`SkinUiMath` 消费、tscn 节点树、Login 未动、构建。

## 对照 task-3-skin-review-request.md

| 项 | 结果 |
|---|---|
| `SkinWindow.cs`：父本地坐标 + `SkinUiMath.ClampPosition` 拖动 | 通过 |
| `SkinWindow.cs`：关闭 `Hide()` + `Closed` 信号；`EnableDrag` / `EnableClose` / `TitleBarHeight` | 通过 |
| 拖动起始 `MoveToFront()` | 通过 |
| `_Input` 在拖出标题栏后继续拖动（超出 brief 草稿，合理） | 通过 |
| `SkinWindow.tscn`：Background / TitleBarHit / CloseButton / Content | 通过 |
| `SkinButton.cs`：纵向切片 + `normal` / `hover` / `pressed` StyleBox | 通过 |
| `Qhlc.Game.csproj` Compile 两脚本 | 通过 |
| 提交仅含上述 4 文件（Login / Task 4 未改） | 通过 |
| `dotnet build Qhlc.Game.csproj -c Debug` | 通过（复核：0 错误） |

## 行为核对（12278c2）

- **SkinWindow 拖动：** 左键按下标题栏设 `_dragOffset`，`ApplyDragPosition` 将全局鼠标转父 `Control` 本地坐标后钳制；标题栏内 `GuiInput` 与全局 `_Input` 双路径更新位置，松开左键结束拖动。
- **关闭：** `CloseButton.Pressed` → `Hide()` + `EmitSignal(Closed)`；`EnableClose=false` 时隐藏按钮。
- **SkinButton：** `StripTexture` + `FrameCount`；三态帧索引 `0 / min(1,n-1) / min(2,n-1)`，经 `VerticalStripFrame` 生成 `AtlasTexture` + `StyleBoxTexture`。
- **tscn：** `TitleBarHit` `mouse_filter=0`（接收输入）；`Content` `mouse_filter=2`（忽略，不挡标题栏）；子节点顺序使 TitleBarHit / CloseButton 绘制与输入在 Content 之上。

## Notes（非阻塞）

1. tscn 中 `Content.offset_top` 与 TitleBarHit 高度固定 **28px**；`TitleBarHeight` 仅在 `_Ready` 写 TitleBarHit，改 export 不会同步 Content——Task 4 迁 Login 时可一并绑定或文档化默认值 28。
2. `_Ready` 中 `title.Size = new Vector2(Size.X, TitleBarHeight)` 未随窗口 `NOTIFICATION_RESIZED` 更新；当前固定 `custom_minimum_size` 场景可接受。
3. `SkinButton.ApplyStyle` 三次设置 `CustomMinimumSize`（末次为准，帧宽一致时无影响）；无 `.tscn` 符合 brief（仅脚本组件）。
4. 未跑 `check_all.ps1`（report 已说明 Task 3 范围）；无 Godot 运行时手测记录——集成在 Task 4。

## 结论

Task 3 交付与 brief 一致，正确消费 Task 2 `SkinUiMath`；Login 未触碰，可进入 Task 4（Login 壳迁 `SkinWindow`、Close 可换 `SkinButton`）。
