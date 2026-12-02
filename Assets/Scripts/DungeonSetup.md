# Sword-combat dungeon upgrade

## What changed

Modified existing runtime scripts: PlayerInputReader (Shift action), PlayerController (directional air dash), PlayerCombat (SwordHitbox/socket swing), LevelSession (health death/respawn hooks).

New runtime scripts: Combat/IDamageable, Combat/SwordHitbox, Player/PlayerHealth, Enemies/EnemyController, Systems/EncounterRoom, UI/PlayerStabilityReadout. Editor/DungeonUpgradeBuilder assembled the upgraded prefabs/scenes; it refuses to overwrite enemy prefabs and is a one-time upgrade utility, not a button to regenerate ongoing level work.

Preserved without editing: SaveSystem.cs, GameData.cs, MainMenuUI.cs, ThirdPersonCamera.cs, Checkpoint.cs, KillPlane.cs, GoalZone.cs and PlayerSpeedReadout.cs. The existing B-hop, jump buffer, air-strafing and double-jump settings remain in PlayerController. The original IMeleeDamageable contract is retained for the old fallback combat path; the upgraded sword prefabs use IDamageable.

New prefabs:
- Assets/Prefabs/Player/Player.prefab
- Assets/Prefabs/Enemies/BasicEnemy.prefab
- Assets/Prefabs/Enemies/BruteEnemy.prefab
- Assets/Prefabs/Enemies/FlyingEnemy.prefab

AI Navigation 2.0.16 was installed for ground-enemy pathfinding. Input System 1.20.1, URP 17.6.0 and existing UI remain in use. MainMenu and its save/reset/completion buttons were not rebuilt. Build scene order is unchanged.

## Play

Open Assets/Scenes/MainMenu.unity and select a level. WASD moves relative to the camera; mouse orbits; Space jumps/double jumps; left click attacks; left Shift dashes while airborne. F5 saves, Tab saves and returns to MainMenu, Escape releases the cursor, and the next left click captures it without attacking.

### Air dash defaults

Speed 18 m/s, duration .20 s, cooldown .45 s, one charge per landing. Direction reads current WASD relative to horizontal camera forward; no input uses player forward. Gravity pauses for the burst and resumes the prior vertical velocity afterward. Horizontal dash momentum is retained for subsequent air strafing/B-hops and respects the existing 20 m/s cap. Jump inputs are not consumed mid-dash; charges reset on ground contact and teleport. The cooldown is not bypassed by landing.

### Sword / stability

The player keeps the existing buffered three-hit combo, windup/active/recovery timings and additive forward lunges. SwordHitbox is attached to WeaponSocket and samples an owner-relative swing volume only during active frames. The visible sword socket sweeps and the gold slash arc appears during these windows. A receiver is hit once per swing; teams prevent friendly fire; Default-layer walls block hits.

Vessel Stability starts at 100. Damage grants .55 s of invulnerability. Death uses LevelSession.Respawn to return to the checkpoint, cancel combat/dash, restore stability and grant 1.5 s of protection. A player-attributed enemy kill recovers 8 stability, capped at maximum. Stability is intentionally not added to the save schema; Continue/respawn starts with full stability.

## Model replacement

All characters keep gameplay components on an unscaled root and visual primitives under ModelRoot. Root colliders are not attached to replaceable mesh parts.

Player root: CharacterController, PlayerInputReader, PlayerController, PlayerCombat, PlayerHealth.

Enemy root: EnemyController, CapsuleCollider, kinematic Rigidbody; Basic/Brute also have NavMeshAgent. Flying uses collision-aware direct movement and has no NavMeshAgent.

Hierarchy includes ModelRoot/Hips/Spine, Head, paired upper/lower legs, feet, upper arms, forearms, hands, and RightHand/WeaponSocket. The sword grip, guard and blade are socket children. Brute adds enlarged shoulders/chest armor/helmet crest; Flying adds compound wings and halo.

These are humanoid-ready placeholder transforms, NOT a skinned rig or a Humanoid Avatar. To swap a rigged model later:
1. Keep the gameplay root, scale and root collider unchanged.
2. Add the imported model under ModelRoot and hide/remove only the primitive visual parts after checking references.
3. Reparent the sword/WeaponSocket to the imported right-hand bone. Update PlayerCombat or EnemyController Weapon Socket reference.
4. Keep SwordHitbox Owner pointing to the gameplay root. Update the SwordHitbox reference if you move it to a replacement socket. The hit volume remains owner-relative, so model swaps do not alter range accidentally.
5. Keep slash and telegraph references valid. EnemyController Model Root should refer to the replaceable visual container.
6. Add an Animator under ModelRoot. Disable root motion unless you deliberately integrate it with the existing motor/agent. Replace procedural socket rotation with animation-driven rotation when adding real attack clips; do not run both on the same bone.

The reusable Player.prefab has no scene-camera reference. Each level instance overrides PlayerController Camera to its Main Camera; the camera Target/Input and LevelSession references are already assigned.

## Enemy state machines

States: Idle/Patrol, Chase, Windup, Attack, Cooldown, Stagger, Dead. Encounters supply the player reference explicitly; enemies do not search globally. EnemyController State and Health are public read-only properties for future animation/UI adapters.

| Type | HP | Move speed | Damage | Windup | Active | Cooldown | Stagger threshold |
|---|---:|---:|---:|---:|---:|---:|---:|
| Basic | 36 | 3.5 | 14 | .60 | .25 | 1.20 | 10 |
| Brute | 100 | 2.1 | 32 | 1.10 | .40 | 1.70 | 45 |
| Flying | 30 | 4.0 | 18 | .80 | .65 | 1.20 | 10 |

Stagger threshold is accumulated incoming damage (poise), reset on stagger/respawn. Brutes resist several light hits before interruption. Windup tracks the player for its first two-thirds and then locks aim so attacks are dodgeable. Basic/Brute make short forward sword steps. Flying hovers at configurable height (3 m), telegraphs a locked-target melee dive at 11 m/s, then returns to altitude. Wings/armor remain collider-free; root CapsuleCollider receives damage. Dead enemies stop attacking, disable collision/navigation, notify their encounter, tilt their visual model, then become inactive.

## Dungeon layouts

Level_01: three 28 m rooms, 6 m corridors, stone walls, 6 m doorways, pillars and warm braziers. Encounters: 2 Basic; then 3 Basic + 1 Brute; then 3 Basic + 1 Brute (10 enemies total).

Level_02: four 36 m cathedral rooms with 11 m walls, pillars, side ledges/access ramps and optional rafters. Encounters: 2 Basic + 1 Brute + 1 Flying; 3 Basic + 1 Brute + 1 Flying; then two rooms each with 3 Basic + 1 Brute + 2 Flying (21 enemies total). The ground route is continuous; elevated geometry is optional combat positioning, not a mandatory jumping puzzle. Roofs are open in the whitebox to permit scene inspection.

Each room has an EncounterRoom trigger and solid exit gate. Entering starts only that room's enemies. Exit gates remain barred until all assigned enemies die. Enemies stay within room bounds. The entry remains open for retreat. Enemy scene instances start inactive; this is intentional. The first encounter starts immediately because StartSpawn is inside its trigger.

Green checkpoint strips sit between rooms and beyond the last room. A broad kill trigger below the dungeon and the LevelSession kill-height fallback remain. A gold-post goal alcove beyond the final gate retains Level_01 -> Level_02 -> MainMenu progression.

### Encounter reset / save behavior

SaveSystem and GameData are unchanged: completedLevels, lastActiveScene, playerPosition, playerRotation. Continue still restores the saved pose. At scene startup EncounterRoom infers previously passed rooms from saved pose.z > Exit Z; this fits these forward (+Z), linear room layouts without adding save fields. Cleared rooms remain cleared in the current session. On death/fall, uncleared encounters reset their enemies and gates; if the checkpoint lies inside a room, it restarts immediately.

For a future branching dungeon, replace the +Z inference with explicit per-room save data; do not assume this simple inference supports arbitrary room orientations. Saving inside an uncleared room restarts that room on Continue, not its partial enemy HP. Selecting Level 1/2 starts that level fresh while retaining completed-level badges.

**Old traversal saves:** the schema and save file were not deleted or migrated. Their coordinates refer to the old obstacle courses and may be outside the rebuilt rooms. Prefer selecting a level fresh from MainMenu and reaching a new checkpoint. This retains completion progress and replaces only the active pose. Reset Save Data is optional and also clears completion badges; use it only if desired.

## Quick Inspector / NavMesh setup

- DungeonGeometry: NavMeshSurface, default Humanoid agent type, Collect Objects = Current Object Hierarchy, Use Geometry = Physics Colliders, Include Layers = Default. The supplied levels have baked assets at Assets/Scenes/Level_01_DungeonNavMesh.asset and Level_02_DungeonNavMesh.asset.
- Ground enemy NavMeshAgent: default Humanoid agent type, auto repath on; Basic radius .4/height 2, Brute radius .65/height 2.8. Root Rigidbody must stay kinematic. Do not add an active NavMeshObstacle to an agent root.
- The generous 6 m doorways/pillar clearance support both sizes on the shared surface. If you later add tight spaces/low ceilings, define and bake a separate Brute agent type rather than assuming humanoid clearance is sufficient.
- Static floors/walls/pillars belong under DungeonGeometry on Default. Re-bake NavMeshSurface after moving them and save the scene/navigation data.
- Exit gates live outside DungeonGeometry so they are excluded from the static bake. Each has a Box NavMeshObstacle with carving enabled; disabling the cleared gate removes its obstruction. Gate local obstacle size is (1,1,1), scaled by the gate transform to match its (6,8,.4) world dimensions.
- Player/enemy roots and visual parts use built-in Ignore Raycast (layer 2). Sword Target Mask includes that layer; Wall Mask, player Ground Mask and camera Collision Mask include Default only. Do not move combat roots to another layer without updating hit masks. All character visual primitives have no colliders.
- EncounterRoom: assign LevelSession, PlayerHealth, enemy array, exit gate and correct world Exit Z. Its BoxCollider must be a trigger; its Rigidbody kinematic. Keep its bounds clear of neighboring room interiors.
- Spawn enemy prefab instances inside their room bounds and on NavMesh (ground types) or at hover altitude (Flying). Assign them to exactly one room's enemy array and leave them inactive initially.
- Checkpoint: assign session and a safe feet-position Transform on solid ground outside the goal trigger. GoalZone: keep existing next-scene string and session.
- PlayerStabilityReadout: assign PlayerHealth and TMP label. Existing speed/combo HUD is retained.

## Verification

Confirmed after reconnection: all prefabs/scripts/scenes exist; scripts compile with no current console errors; all assigned dungeon runtime references are non-null; zero missing scripts; Level_01 has 3 rooms/10 enemies and Level_02 has 4 rooms/21 enemies; baked navigation is present and every ground-enemy spawn samples onto it. Scene-view geometry checks show connected floors, doorways, corridors, pillars and cathedral ledges/rafters.

With permission, Reload Domain was temporarily enabled for automated Play Mode tests, then the original setting was restored. Verified in runtime: Basic NavMesh chase; WASD-directed air dash, no-input forward dash, gravity suspension, charge exhaustion/reset; buffered three-hit sword damage (one hit per swing); kill stability recovery; death/checkpoint restoration and uncleared-room reset; enemy-count/gate unlocking; corridor/final checkpoint autosaves; Flying windup/attack/cooldown; mixed room activation; walking into the final goal; original menu completion badge and Continue safe-pose restoration. The test harness's keyboard state handling and same-frame teleport assumptions were corrected; no gameplay workaround was added for those test issues. Original save bytes were restored exactly; temporary scripts/stages were removed; the editor is out of Play Mode.

Remaining manual verification: subjective combat/movement balance, a complete human playthrough of both routes, jumping/dashing into Flying enemies, and visual runtime HUD/slash presentation at different screen sizes. Static scene geometry and compound prefab silhouettes were visually inspected; the runtime tests verified HUD state/badges programmatically rather than with a Game View screenshot.

Manual checks: jump and Shift with W/A/S/D/no input; exhaust dash charge and land; click three buffered sword hits; watch gold windup and evade; kill all room enemies to open gate; damage/death/fall to verify checkpoint reset and stability restoration; double jump/dash to hit Flying; clear both levels and verify existing completion badges/Continue.
