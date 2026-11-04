# Skin UI Pipeline — Final Whole-Branch Review

| 字段 | 值 |
|------|-----|
| Base | `a1600947fc6095ec75aa18a0c50887bbca71bae4` |
| HEAD | `f9df921`（5 commits） |
| Spec | `docs/superpowers/specs/2026-11-04-godot-skin-ui-pipeline-design.md` |
| Plan | `docs/superpowers/plans/2026-11-04-godot-skin-ui-pipeline.md` |
| Scope | 只读审查；未改 `src/` / `tests/` |

## Commits

`217244a` 治理 → `1d26775` SkinUiMath → `12278c2` SkinWindow/SkinButton → `4e42778` Login → `f9df921` howto/CHG 验收。

## Strengths

- **追溯完整**：REQ-0005、CHG-0007（scope `ui|tests|governance`）、TEST-0007 与 `SkinUiMathTests` 两则 `[Trait]` 一致；术语 `skin_window` / `skin_button` 已登记。
- **架构对齐计划**：纯逻辑在 `src/Qhlc.Core/Public/SkinUiMath.cs`（无 Godot 依赖）；`SkinWindow` / `SkinButton` 消费同一 API；未污染 `WorldMapController`。
- **SkinWindow 行为**：标题栏 `GuiInput` + 全局 `_Input` 结束拖拽（优于 plan 草稿）；`MoveToFront`；`SkinUiMath.ClampPosition` 钳制；导出 `EnableDrag` / `EnableClose` / `Closed`。
- **登录示范**：`Login.tscn` 实例化 `SkinWindow.tscn`；编辑器绑定 `STARTUP.bmp` 与 `btn_001.bmp` 三态；`LoginController` 禁用拖/关；`EnterGame` 仍由 `GameMain` 接走图；BMP 回退 + `FallbackBackground` 保留。
- **文档与门禁**：`docs/ui/skin-window-howto.zh-CN.md` 映射规格 §5；`dotnet build Qhlc.Game` 0 错误；`QHLC_ACTIVE_CHG=CHG-0007` → `scripts/check_all.ps1` **全部通过**（含 TEST-0007）。

## Issues

1. **规格 §4**：模板 `CloseButton` 为普通 `Button`（文本 `X`），非 `SkinButton`；浮动窗关闭控件未示范皮肤三态。
2. **规格 §7**：`SkinButton` 缺纹理时静默 `return`（无日志、无可见占位）；howto FAQ「缺纹理有日志」与实现不完全一致（登录底图回退有日志/色块，按钮无）。
3. **CHG-0007**：`manual_review.confirmed: true` 描述将 TEST-0007 与 Godot 手测混写；自动化已验，**编辑器/GUI 手测无仓库内证据**（与 CHG-0006 模式一致但易误读为手测已完成）。
4. **TEST-0007 深度**：仅 happy path（等分 3 帧、钳制一例）；无 `frameCount=1` 回退、非法参数、高度非整除余像素等边界（规格允许帧不足回退，但未单测）。
5. **治理小隙**：CHG `documentation` 未列 `docs/ui/skin-window-howto.zh-CN.md`（`check_all` 仍过）。
6. **Login 按钮**：`EnterButton` 仍带 `text = "进入游戏"`，与 `StyleBoxTexture` 叠用可能视觉冗余（编辑器可后续清 text）。

## Spec / Plan Coverage

| 项 | 状态 |
|----|------|
| 纵向 btn + SkinButton | 是 |
| SkinWindow 拖/关/置顶 | 是（关为 generic Button） |
| Login 编辑器可视化 + EnterGame | 是 |
| 新手五步 howto | 是 |
| 错误回退（§7 全表） | 部分（底图 OK，按钮/关按钮弱） |
| 批量 menu 还原 | 否（非目标） |

## Assessment

**SHIP** — 计划五 Task 已落地，REQ/CHG/TEST 与 `check_all` 闭环；剩余为规格 polish 与 Godot 手测留痕，不阻塞合并本垂直切片。

## Verification Run (reviewer)

- `dotnet test … SkinUiMathTests`：2/2 通过  
- `dotnet build Qhlc.Game.csproj -c Debug`：0 错误  
- `QHLC_ACTIVE_CHG=CHG-0007` + `scripts/check_all.ps1`：通过  
