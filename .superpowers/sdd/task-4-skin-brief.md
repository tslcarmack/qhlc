### Task 4: 登录壳接入 SkinWindow

**Files:**
- Modify: `scenes/ui/Login.tscn`
- Modify: `scenes/ui/LoginController.cs`
- Modify: `GameMain.cs`（仅当实例类型/信号需调整）

**Interfaces:**
- Consumes: `SkinWindow`, `SkinButton`, 现有 `EnterGame` 信号
- Produces: 编辑器可见的登录布局；全屏登录默认 `EnableDrag=false`、`EnableClose=false`

- [ ] **Step 1: 重构 Login.tscn**

- 根可仍为 `LoginController : Control`，子节点挂载 `SkinWindow` 实例，**或**让 `LoginController` 继承/`[Tool]` 组合 SkinWindow。
- **推荐组合：** 根 `LoginController` 全屏；子 `SkinWindow` 居中（或全铺底图）；`Content/EnterButton` 为 `SkinButton`。
- 底图：在编辑器为 `Background` 指定已导入的登录/form 纹理（路径示例 `res://assets/menu/skins/default/...` 或现用 `assets/pic` 已导入资源）；去掉「仅运行时盲找 BMP」作为主路径。
- `LoginController._Ready`：`EnableDrag/EnableClose = false`（登录壳）；`EnterButton.Pressed` → `EmitSignal(EnterGame)`。

- [ ] **Step 2: 精简 LoginController**

删除或降级运行时 `NtsBmp.Decode` 主路径为可选回退（纹理未指定时）。

- [ ] **Step 3: 编译**

Run: `dotnet build Qhlc.Game.csproj -c Debug`  
Expected: 0 errors

- [ ] **Step 4: Godot 手测清单**

1. 打开 `Login.tscn`：看得见底图与按钮  
2. 运行：点「进入游戏」进入走图  
3. （可选）临时打开拖拽验证 SkinWindow  

- [ ] **Step 5: Commit**

```bash
git add scenes/ui/Login.tscn scenes/ui/LoginController.cs
git commit -m "feat(ui): Login uses SkinWindow template in editor"
```

---


