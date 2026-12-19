# SDD Progress Ledger
Branch: main
Worktree: d:\code\qhlc (in place, user chose B)
Plan: docs/superpowers/plans/2026-12-19-battle-npc-appearance.md
Started: 2026-12-19
CHG: CHG-0010
Scope confirmed: 2026-12-19 user said 继续 after scope list (core, player, tests, governance)

Task 1: complete (commits 6ca2f9c..d2868d9, review clean)
Minor: REQ-0008.yaml / CHG-0010.yaml missing trailing newline; recovery.notes English per brief.

Task 2: complete (commits d2868d9..65170ca, review clean)
Minor: per-frame re-resolve of NPC archives; no Core test for existing 1024/1010 callers; NpcJmaTests.cs may miss trailing newline; check_all not run until Task 7.

Task 3: complete (commits 65170ca..2053d91, review clean)
Minor: ToDictionary throws on duplicate Npc.Id; no test for missing battle slots omitting enemy; ContentResolverTests.AssetsRoot checks Npc.Dat not 001.jma; GameMain npcBlocks log deferred to Task 6.
⚠️ resolved: user confirmed CHG-0010 scope (继续); local assets/jma/001.jma exists so tests asserted; check_all deferred to Task 7; --full-battle shares TryPickParty.

Task 4: complete (commits 2053d91..06ddf5b, review clean)
Minor: missing-table NpcBlockId=0 untested; factory test asserts BodyBlockId only on npcs[0]; enemy equip test does not reassert BodyBlockId 2000.
⚠️ resolved: user confirmed CHG-0010 scope; check_all deferred to Task 7; views still draw BodyBlockId which is Task 5/6.

Task 5: complete (commits 06ddf5b..a4ef4a1, review clean)
Minor: idle test matches size/origin not RGBA; optional 2000 size check is redundant; walk slots 0-7 lack dedicated animator test.
Plan-mandated weak animator assertions: user chose strengthen to spec §5.
⚠️ resolved: check_all and hand-test deferred to Task 7; ActorView NPC DrawOffset is Task 6.

Task 6: complete (commits a4ef4a1..50d3e5c, review clean)
Minor: fallback idle while pose!=16 plays once then holds last frame; CHG documentation omitted ActorAnimator.cs; stand-sprite fallback still uses seq 0.
⚠️ resolved: scope confirmed; visuals deferred to Task 7; battle walk 0-7 missing would fall back to team idle per spec.

Task 7: complete (commits 50d3e5c..aac4d29, review clean)
Minor: CHG recovery notes still mention CRLF format block; architecture map path says Game reads 001 though ActorAnimator reads frames; lookup row omits ActorView/ActorAnimator; CHG-0010.yaml missing trailing newline.
⚠️ resolved: TEST-0010 12/12; after local format, check_all fails only on unconfirmed manual_review (same as CHG-0008/0009); visuals remain unchecked and confirmed stays false.

Final review fix: bce63d4 loop NPC idle after missing battle slots.
Visual hand-test still pending. HEAD bce63d4. main ahead of origin by 13.
