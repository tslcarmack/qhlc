### Task 1: 登记 REQ/CHG/术语

**Files:**
- Create: `governance/trace/requirements/REQ-0005.yaml`
- Create: `governance/trace/changes/CHG-0007.yaml`
- Modify: `governance/registry/terms.zh-CN.yaml`

**Interfaces:**
- Produces: 用户确认的 CHG scope：`ui`, `tests`, `governance`（场景脚本在 Game/`scenes/ui`；纯逻辑测在 Core.Tests）
- Produces: TraceId `TEST-0007`

- [ ] **Step 1: 写 REQ-0005**

```yaml
id: REQ-0005
title: Godot 皮肤 UI 管线与可拖动窗体
module: MOD-UI
status: active
priority: high
description_zh: >
  建立 form/btn 皮肤约定与 SkinWindow（拖动/关闭），登录壳在编辑器可视化，
  进入游戏仍接现有走图流程。
acceptance:
  - SkinWindow 支持标题栏拖动、关闭、置顶
  - btn 纵向状态可应用到 SkinButton
  - Login 场景编辑器可见底图与进入按钮
  - 纯逻辑切片/钳制有 TEST-0007
tests:
  - TEST-0007
```

- [ ] **Step 2: 写 CHG-0007**

```yaml
id: CHG-0007
title: 实现皮肤 UI 管线与登录 SkinWindow 示范
requirements:
  - REQ-0005
scope:
  - ui
  - tests
  - governance
impact:
  modules:
    - MOD-UI
    - MOD-CORE
  apis: []
  data_migration: false
  manual_review:
    - description: Godot 手测登录可视化、按钮态、拖动/关闭开关、进入走图
      confirmed: false
acceptance:
  - 符合 REQ-0005
verification:
  tests:
    - TEST-0007
  checks:
    - architecture
    - contracts
    - doc-language
documentation:
  - docs/superpowers/specs/2026-11-04-godot-skin-ui-pipeline-design.md
  - docs/superpowers/plans/2026-11-04-godot-skin-ui-pipeline.md
recovery:
  rollback: code_only
  notes: ""
approvals:
  implementer: self
  reviewer: optional
  merged_by: self
```

- [ ] **Step 3: 增补术语**

在 `terms.zh-CN.yaml` 追加：

```yaml
  - concept: skin_window
    name_zh: 皮肤窗体
    identifier_en: SkinWindow
    forbidden_aliases: []

  - concept: skin_button
    name_zh: 皮肤按钮
    identifier_en: SkinButton
    forbidden_aliases: []
```

- [ ] **Step 4: 请用户确认 CHG-0007 scope（含 `governance`）**

对话中列出 scope 并等待确认后再改测试与场景脚本。

- [ ] **Step 5: Commit**

```bash
git add governance/trace/requirements/REQ-0005.yaml governance/trace/changes/CHG-0007.yaml governance/registry/terms.zh-CN.yaml
git commit -m "chore(gov): CHG-0007 skin UI pipeline scope"
```

---


