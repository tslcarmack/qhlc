### Task 5: 新手复制说明 + CHG 验收 + check_all

**Files:**
- Modify: `docs/superpowers/specs/2026-11-04-godot-skin-ui-pipeline-design.md`（可选：在文末加「实现附注」链到场景路径，或单独 `docs/superpowers/specs/` 不改规格、写短 `docs/ui/skin-window-howto.zh-CN.md`）
- Create: `docs/ui/skin-window-howto.zh-CN.md`
- Modify: `governance/trace/changes/CHG-0007.yaml`（`manual_review.confirmed`）

- [ ] **Step 1: 写 how-to（简体中文）**

内容包含规格 §5 五步：复制 SkinWindow → 换底图 → 标定 TitleBarHit → Content 摆控件 → 运行验证。

- [ ] **Step 2: 确认 manual_review**

手测通过后将 CHG-0007 `manual_review.confirmed: true`（描述写明自动化 + 建议手测）。

- [ ] **Step 3: check_all**

```powershell
$env:QHLC_ACTIVE_CHG='CHG-0007'
powershell -NoProfile -File scripts/check_all.ps1
```

Expected: 全部通过

- [ ] **Step 4: Commit**

```bash
git add docs/ui/skin-window-howto.zh-CN.md governance/trace/changes/CHG-0007.yaml
git commit -m "docs(ui): SkinWindow howto and CHG-0007 verification"
```

---


