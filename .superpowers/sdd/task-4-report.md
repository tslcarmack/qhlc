# Task 4 Report: EquipmentItem + AppearanceLayers

## Status

**Complete** — TDD: `AppearanceLayersTests` + catalog assert → implement → 49 tests PASS.

## Artifacts

| File | Action |
|------|--------|
| `ItemAppearance.cs` | `ResolveWeaponBlock(pack7, WeapBodyTable)` |
| `EquipmentItem.cs` | `Pack7`, `Pack8` |
| `ItemEquipCatalog.cs` | inject `WeapBodyTable`; fill packs + weapon block |
| `AppearanceLayers.cs` | body + weapon + empty `PartOverrides` |
| `Character.cs` | `GetAppearanceLayers()`; `GetAppearanceBlocks()` delegates |
| `GameMain.cs` | load `WeapBodyTable` for catalog |
| `AppearanceLayersTests.cs` | 10002→1039, 10003→1009; equip layers |

## Tests

- `TraceId=TEST-0009` — catalog knives, character equip layers

## Commit

`feat(player): appearance layers from equip weapon model`

## Next

Task 5: `ActorAnimator` / JMA consume `GetAppearanceLayers()`.
