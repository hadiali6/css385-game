# Player weapon build verification

The initial delivery results below are historical. **Follow-up completion** at the end records the current implementation and verification status.

## Installed
- Four builds: sword/shield, greatsword, warhammer, polearm; three mutually exclusive perks each.
- Existing male skeleton Avatar, armor, movement settings and enemy presentation retained.
- Player-only masculine clip copies and layered Animator; no female or neutral animation clips.
- Animated blade/head/polearm/shield contact, attack buffers and cancellation, frontal guard and shield bash.
- Four repeatable start/checkpoint zones in Level 01 and five in Level 02; uGUI selection, Apply/Cancel, HUD/prompt, pause/input cleanup.
- Version-2 weapon/perk persistence; version-1 pose/completion migration and unknown-ID defaults.

## Verification performed
- Compilation checked incrementally and after changes.
- 20 Edit Mode assertions/tests passed: seven new weapon test cases plus existing enemy AI regressions.
- Final multi-frame Play Mode bootstrap: 41 checks passed, one assertion failed (greatsword contact during the full attack sequence).
- Sword, warhammer and polearm each registered exactly one expected damage hit in the runtime contact probes and closed contact after recovery.
- Runtime guard: RMB event, Bulwark 70% frontal reduction, rear/unknown-source bypass; shield bash starts without simultaneous guard.
- Runtime loadout: open, pause/input block, cancel, apply weapon/perk, save, respawn, level transition and pause cleanup in both levels.
- Event-driven movement, jump and airborne dash passed runtime checks.
- Runtime loadout screenshot inspected: readable weapon/perk choices, selected state and Apply/Cancel buttons; no clipped/overlapping panel text.
- Retargeted armored skeleton inspected from multiple angles. Baked body minimum Y approximately 0.052 at the existing spawn Y=0.08; no blanket hip/leg/arm resets.
- Isolated deterministic greatsword pose/contact check: expected 30.6 damage registered once (HP 1000 -> 969.4); repeated sample stayed at one hit.
- User's original save bytes and Domain Reload settings were restored after all temporary tests.

## Outstanding acceptance
The full runtime greatsword probe was interrupted around normalized animation time 0.11, before its contact window. Its target remained at HP 1000 instead of 969.4. Isolated geometry/contact sampling passes, but the complete runtime attack sequence is NOT certified. No fourth consecutive runtime run was attempted. A manual greatsword encounter check or a fresh focused diagnostic session is required before declaring full acceptance.

The dedicated NUnit Play Mode test file was created; the multi-frame bootstrap was used for this session's runtime checks. A Windows standalone build, extended encounter balancing against every archetype, focus-loss/file-write-failure automation, and actual small-resolution screenshot were not performed. The UI is anchored/scaled to the existing Canvas; the inspected screenshot was approximately 2048x1024.

## Animation limitations
- Greatsword and warhammer intentionally share the supplied masculine 2H attack.
- Guard is an approximation from a masked masculine combat idle; no dedicated block clip was supplied.
- Jump/dash mechanics are retained with static masculine airborne/dash poses; attacks/guard are unavailable in air in this approved first pass.
- Existing immediate death/respawn remains; no death-animation delay was added.

## Maintenance
Do not run DungeonUpgradeBuilder to regenerate levels/player prefabs without preserving this setup; it can overwrite the new wiring. Vendor animations/materials and shared enemy bridge/hitbox were not rewritten. Player-only contact provides bounded knockback displacement because the existing enemy TakeDamage API had no knockback implementation.

## Follow-up completion — current status
- Primary attacks work in midair for all four weapons and are no longer canceled merely by leaving/landing on the ground. Upper-body animation runs over a static lower-body airborne pose; the whole Animator is no longer frozen.
- Guard/bash remain grounded-only; actual dash still interrupts/blocks simultaneous melee, and an attack can start again in midair after dash ends.
- Horizontal speed damage is snapshotted at swing start: 0–8 units/s = 1.0x, 14 = 1.25x, 20+ = 1.5x. Perks compose once; vertical falling speed and the same swing's later lunge/speed changes do not change the damage snapshot. Shield-bash base damage uses the same multiplier path.
- Shield mounting is rotated approximately -90 degrees around the wrapper's local X axis. The visible mesh and face contact markers rotate together; both level instance overrides are corrected. It remains rig-relative rather than forced world-forward every frame.
- Confirmed enemy health loss emits a short pooled red-droplet burst at contact, including killing blows. Misses and duplicate samples emit no extra blood. The blood pool is prewarmed and capped at 12 effect systems; there is no bleed status/DOT.
- Actual airborne dash emits pale cyan wind streaks behind horizontal velocity. Emission stops at dash end; teleport/respawn, disable, input clear, death and focus-loss paths clear effects. Movement values, dash duration/charges and save schema were not changed.

### Fresh checks
- 28 Edit Mode tests passed with zero failures, including momentum boundaries, shield idle orientation, particle prefab setup and existing weapon/enemy regressions.
- Final self-contained Play Mode verification passed **54 checks with zero failures**.
- All four full airborne swing timelines on Level 02 registered exactly one expected damage hit and one impact burst, then closed their windows. Greatsword target HP reached 969.4 from 1000 (30.6 damage), resolving the earlier focused-test interruption under the new attack eligibility logic.
- Level 01 also used the corrected shared player/effect prefab and allowed aerial primary attacks for all four weapons.
- Runtime momentum snapshot, dash emission/direction/end, ground-dash rejection, post-dash aerial attack, teleport particle cleanup, missed-swing feedback suppression and lethal-hit feedback passed.
- Runtime screenshots were inspected: red impact droplets are visibly red, cyan dash streaks trail the player, and the shield is upright with its broad face visible. Natural animated shield tilt is permitted; the measured normal Y was about 0.267 and up alignment about 0.907, not a horizontal platter.
- Initial particle material produced the wrong visible impact color despite red vertex settings; the final blood material uses explicit red URP Unlit tint and shrinking droplets, and the corrected appearance was verified in Play Mode.
- The editor initially ignored a forced test-script reload; the compiled self-contained bootstrap was explicitly launched, and the full final run completed. This is a test-environment limitation, not a gameplay timeout.

### Verification limits
The runtime tests use isolated non-colliding target probes and a temporary floor, plus both real level prefab consumers. They are not an extended balance playthrough against every enemy archetype. The dedicated NUnit Play Mode file was updated; the session's runtime assertions were executed using the self-contained bootstrap. A Windows build, detailed shield-bash motion review, and automated focus-loss/file-write-failure scenarios were not rerun. Existing loadout/save regressions remain covered by the prior tests and unchanged save implementation.

Temporary test camera/actors/floor and screenshots are not part of the shipped levels. Original save bytes and Domain Reload configuration are restored during cleanup; the editor is left outside Play Mode.
