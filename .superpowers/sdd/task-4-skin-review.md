# Task 4 Review: Login SkinWindow 接入

**Verdict:** `APPROVED_WITH_NOTES`  
**Commit:** `4e42778` (`feat(ui): Login uses SkinWindow template in editor`)  
**Reviewer scope:** 对照 task-4-skin-brief / review-request；核对 SkinWindow 组合、drag/close 关闭、EnterGame、编辑器纹理、构建。

## 对照 task-4-skin-review-request.md

| 项 | 结果 |
|---|---|
| `Login.tscn`：`LoginShell` 实例 `SkinWindow.tscn` 全屏，`EnableDrag`/`EnableClose` false | 通过 |
| `Background` 编辑器指定 `res://assets/pic/STARTUP.bmp` | 通过（磁盘存在；`.import` 由 Godot 管理） |
| `LoginShell/Content/EnterButton`：`SkinButton` + `btn_001.bmp`（`FrameCount=3`） | 通过 |
| `LoginController`：`EnterButton.Pressed` → `EnterGame`；shell drag/close false | 通过 |
| `NtsBmp` 仅 `Background.Texture == null` 时回退 | 通过（主路径为 tscn 纹理） |
| `GameMain.MountLogin` 仍 `Instantiate<LoginController>()` + `EnterGame` | 通过（本提交未改） |
| 提交仅 `Login.tscn` + `LoginController.cs`（2 文件） | 通过 |
| `dotnet build Qhlc.Game.csproj -c Debug` | 通过（复核：0 错误，0 警告） |

## 行为核对（4e42778）

- **组合：** 根 `LoginController` 全屏；子 `LoginShell`（`SkinWindow`）锚点铺满；覆写 `Background.texture`；按钮挂在模板 `Content` 下，符合 Task 3 节点树（Background / Content / TitleBarHit / CloseButton）。
- **Drag/Close：** `.tscn` export 与 `_Ready` 双重设为 false；`SkinWindow._Ready` 在 `EnableClose=false` 时隐藏关闭钮；`EnableDrag=false` 时标题栏不进入拖动逻辑。全屏登录下标题栏仍占 28px（`Content.offset_top`），关闭钮隐藏——与 Task 3 note 一致。
- **EnterGame：** 信号声明未变；`OnEnterPressed` 仍 `EmitSignal(EnterGame)`；`GameMain` 订阅切 `WorldRoam` 路径有效。
- **编辑器可见性：** `load_steps` 含 `Texture2D`/`PackedScene` 外链，打开 `Login.tscn` 应直接预览 STARTUP 与条带按钮（不依赖 `AssetsRoot` 运行时解码）。

## Notes（非阻塞）

1. **Godot 手测未记录：** CHG-0007 `manual_review.confirmed` 仍为 false；需用户打开场景、运行点「进入游戏」、可选开 drag 验证。
2. **按钮位置：** `EnterButton` offset 沿用旧平面 Login（392–432），相对 STARTUP 艺术稿可能需微调。
3. **冗余但安全：** `_Ready` 再次写 `EnableDrag`/`EnableClose`；若将来仅改 C# 不改 tscn 仍一致；`EnableClose` 可见性仅在 `SkinWindow._Ready` 读一次——登录场景已在实例上 false，无问题。
4. **回退路径：** 纹理缺失时隐藏 shell 内 Background、显示根 `FallbackBackground`；`LoginShell`（含标题栏区域）仍可见——仅极端资源失败场景。
5. 未跑 `check_all.ps1` / 全仓治理检查（本 review 范围：Task 4 皮肤接线）。

## 结论

Task 4 与 brief 一致：登录壳迁 `SkinWindow`、编辑器主路径纹理、EnterGame 与 GameMain 契约保持；构建通过。批准合入代码路径，**待 Godot 手测**后可将 CHG-0007 manual review 标 confirmed。
