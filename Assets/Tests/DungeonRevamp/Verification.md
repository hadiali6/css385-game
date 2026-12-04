# Dungeon Revamp — Implementation & Verification

## Delivered
- Level 01: Cellblock Entry, Storage Workshop, Vaulted Guard Hall.
- Level 02: Processional Hall, Split Height Gallery, Cross Vault Chamber, Grand Crypt.
- New project-owned URP dungeon wrappers: modular floors/walls, ceilings, arches, pillars, native stairs, crates, tables, barrels, cell seating, chains/cages and practical torches/candles.
- Main combat lanes, side loops/sightline blockers and stair-connected side platforms. Gallery has platforms on both sides. All seven rooms retain original progression, exit Z planes, checkpoints and transitions.
- Complete room ceiling coverage (75 tiles in Level 01, 144 in Level 02), plus connector/goal ceilings. Mechanical gates reach vault height, preventing over-gate bypass.
- Realtime warm practical lighting plus one cool shadow-free readability fill per room. No pipeline, package, global lighting or player input changes.
- Original PopolBeast brute model, texture materials and Humanoid Avatar retained. Giant idle/walk/run/unarmed attack/damage clips replace the procedural bone posing on the brute prefab.
- Native Generic demo skeleton model and its idle/walk/attack clips used by Skirmisher and Guard gameplay variants. Both share the single imported model; the embedded weapon is retained, not duplicated.
- Replaced 8 basic skeletons in Level 01 and 11 in Level 02. Retired BasicEnemy and SkeletonBasic assets archived in `Assets/Archive/RetiredEnemies/`; no gameplay scene depends on them. Shared Polytope/player/flyer assets retained.
- Enemy attack profiles drive one continuous windup/contact/recovery timeline. Contact is sampled after animated poses; interruption/death closes damage. Existing AI, vision/memory, room gating and damage interfaces remain compatible.
- Restore-time capsule/support validation recovers invalid saved poses to an authored anchor within the same exit-Z progression band. Valid airborne poses are not forcibly grounded; failure preserves the save instead of advancing progression.

## Important calibration
The retargeted giant attack puts its hands about ±1.2 units laterally and 0.8–1.0 units forward. The initial straight-facing attack missed a centered player. The brute now aims its body -55 degrees during the uncommitted part of windup so the visible right-hand impact reaches the player. Reach is 1.65, stopping distance 1.45, arm radius 0.35; no oversized invisible AoE or procedural arm rewrite was introduced. The corrected isolated runtime test confirmed accepted damage.

Brute profile: roughly 0.944 s windup, 0.334 s active contact, 1.338 s recovery including extra recovery; 24 damage. Patrol speed 1.4, pursuit speed 3.8. Skeleton profiles share the supplied 1.5 s attack with different playback/recovery/damage/health/pursuit tuning.

## Navigation maintenance
Both existing type-0 navigation data assets were updated in place using a conservative shared bake for the largest ground enemy: radius 0.65, height 2.8, voxel 0.13. This also supports the smaller skeletons without adding/changing global agent types. Ceiling roots are excluded from navigation but retain player/camera collision.

Use `ActionPlatformer.Editor.DungeonRevampAuthoring.BakeConservativeNavigation(surface)` for future rebakes. The ordinary NavMeshSurface Bake button reads the unchanged global type-0 defaults (radius 0.5, height 2) and does **not** reproduce the conservative settings. Do not use the retired `DungeonUpgradeBuilder.Upgrade`: it is guarded to prevent overwriting the player systems and new levels. Prefer editing the authored scenes, not wholesale regeneration.

## Verified automatically
### Compilation and final scene audit
- Every created/edited C# file compiled successfully after its targeted corrections.
- Final audit: no missing scripts in either level; no Standard/error-shader dungeon materials.
- All seven rooms retain their original encounter counts and references.
- 30 ground patrol destinations in Level 01 and 45 in Level 02 had complete paths after rebaking.

### Edit Mode: 35 passed, 0 failed, 0 skipped
Full suite includes new DungeonRevampTests plus existing enemy and weapon tests:
- Ordered attack profile phases/contact boundaries and recovery.
- Native Generic skeleton vs valid Humanoid brute compatibility; root motion off.
- New roster and preserved player systems in both scenes.
- Capsule support/airborne validity and same-band recovery/no forward progress award.
- Legacy AI enums, vision/FOV/occlusion, frozen hidden-target memory and finite search.
- Existing weapon/perk definitions, masculine clips, shield fit, momentum caps, equip/persistence and loadout-zone references.

One initial spawn-safety test failed because its fixture incorrectly placed the player capsule on the world layer, causing self-collision. Correcting the fixture to the actual player layer made all 35 tests pass; game safety logic did not need weakening.

### Play Mode regression suite: 7 passed, 0 failed, 0 skipped
- Replacement basic/skirmisher, brute and flyer execute Idle/Patrol/Alert/Attack.
- Level 01: 10/10 enemies visibly moved on real-scene patrols; respawn, single death counting and every gate passed.
- Level 02: 21/21 enemies visibly moved on real-scene patrols; respawn, single death counting and every gate passed.
- All primary player weapons attack in the air and retain their momentum snapshot.
- Loadouts and attacks remain safe across respawn.

### Additional isolated multi-frame runtime evidence
After contact calibration, brute, skirmisher and guard all:
- Reached windup, active contact and recovery; correct hitbox gating.
- Played genuinely changing bone poses and reached normalized attack time 1.
- Registered accepted visible-contact damage.
- Closed damage immediately on death.
Measured right-hand movement: brute approximately 1.766 units, skeleton variants approximately 2.106 units. Brute foot minimum approximately +0.139, not below the floor.

## Visual evidence
Runtime screenshots are retained as `Level_01_Room1.png`–`Level_01_Room3.png` and `Level_02_Room1.png`–`Level_02_Room4.png` in this folder. Representative cellblock and split-height gallery images were visually inspected. The initial enclosed interiors were too dark; the added cool fill made floors, columns and enemies readable while preserving the warm dungeon mood. No magenta/error materials were visible.

Level 02's four screenshots and Level 01's first two were refreshed after the fill-light pass. The final Level 01 photo-only refresh was interrupted before its third image; Room 3's screenshot is from the earlier lighting version. This did not interrupt the completed combat or regression tests. Temporary screenshot-review scene/material and PlayModeTestRunner were removed.

## Windows development build
- Output: `Builds/DungeonRevampSmoke/test.exe`.
- Build result: **Succeeded**, 0 errors, 510 warnings, 243,814,325 bytes.
- Existing enabled build scenes were used; Build Profiles/settings were not changed.
- Warnings are largely from existing Sentis/inference shader variants and vendor mesh pre-baked collision flags. Unity currently pre-baked those collisions for the build; future importer compatibility work should be handled separately rather than changing vendor assets/packages silently.
- An initial attempt to build under Library was rejected by Unity; the output was corrected to the project Builds folder. No package guards/defines were altered.
- Executable production was verified; the standalone executable was **not launched** for an external-player runtime test.

## Cleanup / preservation
- Domain Reload temporarily enabled with user permission, then restored to the original disabled setting (Enter Play Mode Options still enabled).
- There was no existing save when testing began; generated test saves were removed, restoring that original state.
- Final editor state: saved Level 02 in Edit Mode, no compilation in progress, no temporary bootstrap script.
- Scene/prefab backups and test summaries are in `Library/DungeonRevampBackup/` (Library is disposable; use version control for durable backups).

## Explicit limitations / remaining manual checks
- Demo-only skeleton roster: two gameplay variants, not two different imported models. Full-pack skeletons, ranged/caster/block AI are not supplied by this import and remain out of scope.
- Giant pack has one unarmed attack and no discovered death clip. Death uses the existing controlled model-collapse fallback; skeleton stagger uses a restrained frozen pose. No unsupported bespoke clips are claimed.
- Long-form difficulty/pacing, exhaustive camera pitch/ceiling edge cases, every possible old F5 pose and hardware performance/FPS profiling were not exhaustively certified. Automated movement, navigation, combat, room lifecycle and save-safety checks above passed.
- No extra animation/model generation, package-source changes, destructive vendor edits or player-controller replacement.
