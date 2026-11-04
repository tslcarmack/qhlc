# Task 2 Review: SkinUiMath TDD

**Verdict:** `APPROVED_WITH_NOTES`  
**Commit:** `1d26775` (`feat(core): SkinUiMath vertical strip and clamp helpers`)  
**Reviewer scope:** `VerticalStripFrame` / `ClampPosition`、TEST-0007、Core 无 Godot API；对照 task-2-skin-brief 与 review-request。

## 对照 task-2-skin-review-request.md

| 项 | 结果 |
|---|---|
| `src/Qhlc.Core/Public/SkinUiMath.cs` 含 `VerticalStripFrame`、`ClampPosition` | 通过 |
| 实现与 task-2-skin-brief Step 3 一致（元组代替 Rect2I/Vector2） | 通过 |
| `tests/.../SkinUiMathTests.cs` 两则 `[Trait("TraceId", "TEST-0007")]` | 通过 |
| 提交仅含上述 2 文件 | 通过 |
| `dotnet test … SkinUiMathTests` | 通过（复核：2 passed） |
| Core 无 Godot 类型/引用（本 commit） | 通过 |

## 行为核对（1d26775）

- **VerticalStripFrame:** `(40,90,3,1) → (0,30,40,30)`；整除行高；`frameIndex` 钳制；非法尺寸/`frameCount` 抛 `ArgumentOutOfRangeException`。
- **ClampPosition:** 负 X 钳至 0；Y 钳至 `parentH - windowH`（520）；`maxX/maxY` 用 `Math.Max(0, …)` 处理窗大于父区域。

## Notes（非阻塞）

1. 高度不能整除 `frameCount` 时余像素未分配——report 已说明，Task 3 Godot 包装时可文档化或补测。
2. `textureHeight <= 0` 时异常仍用 `nameof(textureWidth)`——与 brief 一致，可后续统一参数名。
3. 未测 `frameIndex` 越界钳制与 throw 路径；本期 brief 仅要求两则 happy path，可接受。
4. `src/Qhlc.Core` 其他文件仍有 “Godot” 注释（如 NtsJpeg）；与本 Task 新增的纯数学 API 无关。

## 结论

Task 2 交付与 CHG-0007 登记的 TEST-0007 单元覆盖一致；可进入 Task 3（Godot `SkinWindow` / `SkinButton` 消费 `SkinUiMath`）。
