# qhlc

Godot 4 2D RPG 模板 + **AI 可治理** 起步包（Superpowers + Cursor）。

## 要求

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Godot 4.7.x **.NET 版**](https://godotengine.org/download)（**不是**标准版；须含 C# 模块，与 `Godot.NET.Sdk/4.7.2` 一致）

## 快速开始

见 [docs/governance/QUICKSTART.zh-CN.md](docs/governance/QUICKSTART.zh-CN.md)。

```powershell
dotnet build qhlc.sln
# PowerShell（在仓库根目录）：
.\scripts\check_all.ps1
# 或 cmd：
scripts\check_all.cmd
```

## 资源目录 `assets/`

游戏图片归入 `assets/images/<模块>/`，玩法数据及表现配置归入 `assets/data/<模块>/`。项目自有资源和图片导入描述纳入 Git；外部原始素材仍单独同步，不覆盖项目子目录。详见[游戏资源存放规范](assets/README.md)。在根目录运行 `./scripts/check_assets.ps1` 检查布局。

## 文档

- [单机 RPG 制作计划与断点恢复](docs/rpg/README.md)，根目录运行 `./scripts/rpg_status.ps1` 查看当前任务。

- [AI 开发约定：代码归属、文件拆分、注释与验证](AGENTS.md)
- [C# 工程结构与功能归属](docs/architecture.zh-CN.md)
- 设计规格：`docs/superpowers/specs/2026-10-31-ai-governance-starter-design.md`
- Superpowers 配合：`docs/governance/superpowers-integration.zh-CN.md`
