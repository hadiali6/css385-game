# Project Overview
- **Game Title:** `test` (current Unity product name; no rename).
- **High-Level Concept:** Improve the existing third-person action-platformer dungeon encounters with readable, predictable enemy behavior. Basic, brute, and flying enemies will idle, follow patrol routes, detect and pursue the player, investigate lost targets, and attack using their existing combat mechanics.
- **Players:** Single player versus AI.
- **Inspiration / Reference Games:** None specified; preserve the current game identity.
- **Tone / Art Direction:** Existing stylized low-poly dungeon and Polytope skeleton characters; retain player armor and character grounding fixes.
- **Target Platform:** Windows standalone (StandaloneWindows64), Unity 6000.6.9f1.
- **Screen Orientation / Resolution:** Existing landscape default, 1024×768; unchanged.
- **Render Pipeline:** Existing URP `PC_RPAsset`; unchanged.

# Game Mechanics
## Core Gameplay Loop
Enter an encounter room → observe enemy patrol routes → approach or evade their vision → fight alerted enemies → exploit attack windups and recovery → defeat all enemies to open the exit gate. Predictable routes and sight rules support player mastery; finite target memory creates tactical evasion without enemies tracking the player through walls.

**Confirmed user choices:** Alert pursues and investigates; authored waypoints and vision; apply to basic, brute, and flying enemies.

### Four primary behaviors
| Behavior | Actions | Transitions |
|---|---|---|
| Idle | Stop movement, retain hover for flyers, pause at spawn or a patrol waypoint; continue checking vision. | Visible living player → Alert; idle timer expires with valid route → Patrol. No usable route → remain Idle safely. |
| Patrol | Follow ordered waypoints, face the direction of travel, pause at each destination. Ground enemies use NavMeshAgent; flyers use collision-aware flight at route altitude. | Visible player → Alert; reach waypoint → Idle before next waypoint; unreachable waypoint → bounded retry/skip, then Idle if none valid. |
| Alert | Pursue a visible player; update last-seen location only when genuinely observed. On sight loss, move to the remembered location and scan for a bounded search duration. | Visible player in valid attack range and unobstructed attack line → Attack; target reacquired → resume pursuit; search expires → return to patrol route. |
| Attack | Run existing windup → active hit window → recovery sequence. Preserve sword lunges, brute slams, flying dives, telegraphs, and damage values. | Recovery finishes → Alert if target remains known, otherwise resume investigation/patrol. Stagger interrupts attacks and closes hitboxes; death is terminal. |

### State architecture and compatibility
Use a lightweight hierarchical FSM inside the existing controller:
- Add `EnemyBehavior { Idle, Patrol, Alert, Attack }` and a read-only `Behavior` property for the four main behaviors.
- Preserve the existing `EnemyState` numeric values and `State`, `StateAge`, attack timing properties, and `Died` event. Existing animation controllers and bridges consume these values, including the player bridge.
- During Alert pursuit/investigation, retain legacy `EnemyState.Chase` as the presentation/movement state. Attack uses existing `Windup`, `Attack`, and `Cooldown` phases. `Stagger` and `Dead` remain combat/lifecycle overrides, not extra primary behaviors.
- Make transitions centralized with entry/exit cleanup: stop navigation when appropriate, clear stale paths, end swings on interruption, update timers once, and restore weapon/effects consistently.
- Do not replace the current controllers with behavior-tree packages or change player code.

**Architecture alternative considered:** Replace the existing state enum with only four values and create a new attack-phase API. This is cleaner in isolation but would require migrating Animator integer conditions and shared presentation logic. The hierarchical approach is recommended to minimize regressions while exposing the requested four behaviors clearly.

### Perception and investigation
- Inspector-tunable sight distance, field of view, eye height, perception interval, lost-sight grace, search duration, and attack eligibility.
- Initial tuning: 18-unit sight radius, 120-degree horizontal field of view, 0.15-second perception cadence, 0.75-second lost-sight grace, 3-second search at last-seen location; adjust after gameplay checks.
- Range + horizontal angle + physics line-of-sight to the player's body. Ignore triggers and the enemy's own collision; use existing wall/geometry layers verified against gates and dungeon colliders.
- Retain last-seen location during the grace interval; never update it from the hidden player's live transform. Reacquisition requires vision; close-range attacks still require range, vertical compatibility, and unobstructed line of attack.
- Incoming valid damage may alert the enemy toward the attack origin, without granting permanent wall-penetrating tracking. Preserve stagger priority.
- Keep pursuits and searches inside the encounter bounds. On invalid/dead target, close hitboxes and safely leave combat until the room resets.
- Bound path retries and investigation travel timeout; never repeatedly request impossible paths forever.

### Patrols and flying behavior
- Scene-authored per-enemy routes with 2–3 waypoints, looped traversal, arrival threshold, and idle duration. Use distinct short routes near each spawn to avoid piling every enemy onto one route.
- Ground waypoint validation: sample with matching agent type/area mask and require a complete path within the room. Patrol stopping distance must be small (approximately 0.2–0.3), rather than the existing combat stopping distance of 1.6–1.8.
- Restore archetype combat stopping distance on Alert/Attack; throttle path updates and guard `pathPending` before arrival checks.
- Flying routes use room-clamped positions at safe hover altitude, wall casts, and obstruction timeout, not ground NavMesh snapping. Retain hover, dive commitment, and recovery altitude.
- Keep current encounter gating: enemies are enabled when the room starts, rather than making all rooms simulate before entry.

## Controls and Input Methods
No player controls change. Preserve the existing event-driven New Input System workflow, movement, attacks, jumps, and dash mechanics. AI needs no input actions.

# UI
No new runtime HUD or menus. Preserve current combat telegraphs.

Editor-only diagnostic layout:
```text
Enemy Inspector
  Current Behavior / Legacy Combat Phase (read-only)
  Perception: radius, FOV, eye height, intervals
  Investigation: last seen, timeout tuning
  Patrol Route: ordered waypoints, pause, arrival tolerance

Scene view: route lines + waypoint markers + vision cone
            + last-seen marker during debugging
```
Gizmos should be visible when selected, avoiding scene clutter. Do not add text labels/fonts or runtime overhead for normal builds.

# Key Asset & Context
## Verified current configuration
- `com.unity.ai.navigation` 2.0.16 installed.
- Loaded `Assets/Scenes/Level_02.unity`: one `DungeonGeometry` NavMeshSurface, PhysicsColliders geometry, agent type 0, baked `Level_02_DungeonNavMesh` data.
- 15 ground agents (11 basic, 4 brute), type 0, all with kinematic rigidbodies; 6 flying enemies without agents.
- Four carving `EncounterExitGate` obstacles; no NavMeshLinks or NavMeshModifiers detected.
- Existing baked agent settings: radius 0.5, height 2. Brute runtime radius 0.65 and height 2.8; verify route clearance, but do not change agent types/rebake solely for this behavior task.
- Four wired encounter rooms in Level 02 with 4/5/6/6 enemies; session and player references connected.
- Domain Reload is currently disabled. Do not change that setting silently; automated tests must use a compatible test workflow, or request permission to enable it temporarily. Manual Play Mode checks remain available.

## Assets to modify/create
- **Modify:** `Assets/Scripts/Enemies/EnemyController.cs` — primary behaviors, perception/memory, patrol progression, transitions, navigation guards, lifecycle reset; preserve public combat API.
- **Create:** `Assets/Scripts/Enemies/EnemyPatrolRoute.cs` — ordered waypoint references and selected route gizmos. No duplicate movement owner.
- **Create:** `Assets/Scripts/Enemies/EnemyPerception.cs` — small reusable/testable perception helper or component, range/FOV/occlusion and bounded sensing cadence; final shape should follow controller conventions.
- **Modify:** `Assets/Prefabs/Enemies/BasicEnemy.prefab`, `BruteEnemy.prefab`, `FlyingEnemy.prefab` — tuning defaults and route/perception component wiring where needed. Scene waypoint references belong to scene instances, not persistent prefab assets.
- **Modify:** `Assets/Scenes/Level_01.unity`, `Level_02.unity` — route marker groups and instance route assignments only; retain geometry, baked NavMeshes, gates, lighting, and spawn positions.
- **Review, modify only if required:** `Assets/Scripts/Systems/EncounterRoom.cs` — keep `Engage(PlayerHealth, Bounds)` and `ResetEnemy(Vector3, Quaternion)` integration intact.
- **Review only unless compatibility adjustment is essential:** `Assets/Scripts/Player/SkeletonAnimatorBridge.cs`, `Assets/Scripts/Enemies/BruteAnimatorBridge.cs`, `Assets/Models/Enemies/Basic/SkeletonBasic.controller`, `Assets/Models/Enemies/Brute/BruteAnimator.controller`. Existing legacy state mapping should avoid modifications.
- **Create tests:** `Assets/Tests/Editor/EnemyAiBehaviorTests.cs` and `Assets/Tests/PlayMode/EnemyAiBehaviorTests.cs`, using the project's verified test assembly structure; establish compatible test discovery without restructuring game assemblies.
- `Assets/Scripts/Editor/DungeonUpgradeBuilder.cs` generates enemy prefabs/scenes. Do not run it or regenerate levels for this task. Document that existing generated routes must be preserved or recreated if that destructive builder is run later.

**Dependency/impact requirement before edits:** Reinspect dependencies and dependents of each changed asset using available dependency tooling; verify both scenes and all three prefabs, especially shared controller/animation consumers. Scene 01 still needs its own route geometry and wiring inspection before authoring.

# Implementation Steps
1. **Confirm impact and baseline.** Inspect Level 01 navigation, spawn/room geometry, route clearances, existing state integer conditions and test setup. Record current damage/timing values, root/feet offsets, and prefab overrides. Dependencies: none.
2. **Add route/perception foundations.** Create the route and perception support files with validated serialized values and deterministic range/FOV helpers. Avoid allocations and unbounded raycasts in frame updates. Dependencies: Step 1.
3. **Refactor controller into hierarchical FSM.** Add four primary behaviors, keep old numeric state contract, centralize transitions, implement timed Idle/Patrol/Alert/Attack and bounded target memory. Reset all timers, waypoints, memory, paths and active damage on respawn/disable. Dependencies: Step 2.
4. **Integrate movement/combat for all archetypes.** Ground agent route validation, stopping-distance switching, steering-facing, retry guards; flyer hover routes, collision-aware investigation and dive recovery. Preserve telegraphs, target lock in final windup, damage, stagger and death cleanup. Dependencies: Step 3.
5. **Author and wire routes in both scenes.** Add route groups beneath each room, assign 2–3 feasible waypoint markers per enemy with spawn-relative paths; configure differing initial idle pauses to reduce synchronization. Apply prefab defaults without overwriting model/rig/armor/grounding changes. Dependencies: Steps 1, 4.
6. **Validate presentation and room lifecycle.** Verify legacy states still drive arms, walking, slams, telegraphs, and death; room clear counting and checkpoint respawn remain intact. Change shared bridges only if evidence requires it. Dependencies: Steps 4–5.
7. **Run tests and tune.** Compile, execute Edit Mode tests, perform Play Mode transition/occlusion/navigation/combat checks in both levels, and capture runtime visuals where available. State clearly if automatic runtime verification is blocked by current editor configuration. Dependencies: Steps 3–6.

# Verification & Testing
- **Deterministic tests:** range/FOV boundaries including behind enemy, zero-distance handling, lost-sight grace and search expiry, timer reset, waypoint cycling/empty routes, transition priorities, and legacy enum numeric values unchanged.
- **Perception runtime tests:** player outside vision remains unnoticed; visible player transitions Idle/Patrol → Alert; wall/pillar/gate blocks sight; last-seen position remains fixed while player is hidden; reacquisition resumes pursuit; expired search returns to route.
- **Patrol runtime tests:** idle pauses happen; ground enemies traverse complete paths rather than stopping at combat distance; no waypoint target outside room; flyers remain airborne, face travel direction and handle blocked routes without infinite stalls.
- **Attack runtime tests:** no attack through walls or outside archetype range; windup and recovery respected; one damage registration per swing; final windup remains non-homing; brute slam/flying dive retained; stagger/disable/death immediately close damage windows.
- **Lifecycle tests:** repeated encounter respawn clears memory/timers/paths, restores health/pose, and restarts Idle; player death does not leave active hitboxes; each enemy death counted once; all-enemies-dead opens gate.
- **Failure cases:** missing route/waypoints, invalid NavMesh spawn, partial/invalid path, player on unreachable raised platform, doorway carving update, duplicate route destinations, destruction of target, room-bound limits.
- **Regression:** player armor and controls unchanged; hips/feet remain grounded after resets; enemies do not clip into floor during movement/attacks; no missing refs, new compiler errors, or repeated navigation error spam.
- **Performance:** perception/path updates throttled (initial 0.15 seconds), no per-frame full-scene searches, no continuous allocations for route/path queries, no unnecessary NavMesh rebake.
- **Acceptance:** all three enemy archetypes visibly execute the four requested behaviors in both levels; pursuits are vision-dependent and investigation finite; existing combat/room mechanics retained. Report automated versus manual verification separately.

---

# Player Animation & Weapon Builds — Current Implementation Scope

This revision retains the earlier enemy-AI plan above as historical context. The current task is the player animation/weapon-build extension below; do not rerun or regenerate the earlier AI implementation. The earlier instruction not to modify player code applied to that AI task, not this explicitly requested player task. Preserve existing enemy behavior and presentation.

# Project Overview
- **Game Title:** `test`; unchanged.
- **High-Level Concept:** Extend the existing single-player third-person dungeon action-platformer with genuine masculine Humanoid melee animations and four distinct weapon builds. Players experiment with weapons and mutually exclusive perks at checkpoints, then use their chosen strengths against existing encounters.
- **Players:** Single player versus existing AI.
- **Inspiration / Reference Games:** None specified; retain the existing game identity rather than introducing a Souls-style movement overhaul.
- **Tone / Art Direction:** Existing stylized low-poly dungeon and armored male skeleton player. Keep the current player model, armor, Avatar, scale, capsule, camera, and grounding. Reuse imported weapon meshes; no character or animation generation.
- **Target Platform:** Windows standalone, Unity 6000.6.9f1.
- **Screen Orientation / Resolution:** Existing landscape defaults (previous plan records 1024×768); responsive UI also checked at 1920×1080. Do not change player resolution settings.
- **Render Pipeline:** Verified URP `PC_RPAsset`; create compatible material copies for new weapon wrappers without modifying vendor assets.

# Game Mechanics
## Core Gameplay Loop
Reach level start/checkpoint → open loadout → choose one of four weapon builds and one of that weapon's three perks → fight using its reach, commitment, or defense strengths → clear encounter → revisit a checkpoint to experiment. All four weapons and all perks are immediately available. No XP, currency, drops, crafting, inventory grid, upgrade tree, or online backend.

**Confirmed choices:** four distinct builds; checkpoint loadouts with one mutually exclusive perk per weapon. Only masculine animation versions.

### Verified pack contents and proposed roster
Animation root: `Assets/Kevin Iglesias/Human Animations/Animations/`.
Demo weapon model root: `Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Melee Animations/Models/`.

| Pack category | Verified masculine clips | Weapon/build to add | Mechanical role |
|---|---|---|---|
| 1H | `HumanM@Attack1H01_R` and `_L` (1.100 s each), `HumanM@CombatIdle1H01` | Sword + shield; use right-hand sword attack | Balanced short/medium reach, frontal guard and shield bash |
| Shield | `HumanM@AttackShield01` (0.900 s) | Left-hand shield in sword build | Short-reach bash, guard utility; not a standalone fifth build |
| 2H | `HumanM@Attack2H01` (1.600 s), `HumanM@CombatIdle2H01` | Greatsword | Broad blade coverage and moderate knockback; committed recovery |
| 2H, shared | Same 2H clips; no unique hammer attack discovered | Warhammer | Compact head contact, higher damage/knockback, slower recovery; no invented unique slam animation |
| Polearm | `HumanM@AttackPolearm01` (1.367 s), `HumanM@CombatIdlePolearm01` | Polearm | Long reach and narrower contact coverage; weaker close-range crowd handling |

The demo models include `Human_Sword.fbx`, `Human_Dagger.fbx`, `Human_Greatsword.fbx`, `Human_Warhammer.fbx`, `Human_Polearm.fbx`, and `Human_Shield.fbx`. Dagger is deferred. Existing Polytope sword, longsword, mace, pike, short waraxe, and three shield prefabs are mesh options, not evidence of additional bespoke animation families. Ranged weapons are out of scope.

**Visual sources:** retain `PT_Sword_01_a.prefab`, use `PT_Shield_01_a.prefab`, use the pack's `Human_Greatsword.fbx` and `Human_Warhammer.fbx`, and use the pack's `Human_Polearm.fbx`. Create project-owned wrappers/material copies and fit them to hand sockets. Do not relabel a mace as a warhammer. Visually validate imported proportions and grip axes before finalizing hit geometry.

### Perks: one selected per weapon, tradeoffs rather than stacking
Store a remembered selection per weapon. Defaults are the first perk in each row. Values below are initial tuning, not final balance or extra animation assets.

| Build | Perk 1 | Perk 2 | Perk 3 |
|---|---|---|---|
| Sword + shield | **Duelist:** 10% faster sword playback/recovery, 10% lower sword damage | **Bulwark:** 70% frontal guard reduction instead of baseline 50%, sword damage −15% | **Shieldbreaker:** bash knockback +50%, bash cooldown +25% |
| Greatsword | **Sweeper:** blade sweep radius +15%, damage −10% | **Executioner:** damage +20%, recovery +20% | **Momentum:** attack lunge +30%, damage −10% |
| Warhammer | **Crusher:** damage +20%, recovery +25% | **Disruptor:** knockback +50%, damage −10% | **Quick Recovery:** recovery −20%, damage −15% |
| Polearm | **Reach:** tip contact padding +10% of authored reach, damage −15% | **Skirmisher:** recovery −20%, damage −15% | **Impact:** damage +20%, recovery +25% |

Do not scale the visible weapon to implement a perk. Keep hit envelopes close to visible contact; cap extra reach/padding and verify it visually. Use existing damage/knockback APIs; do not introduce armor penetration, bleed, stamina, poise, or new enemy states merely to distinguish weapons. Derive effective stats from immutable definitions each time, preventing repeated equip from accumulating modifiers.

### Attack and defensive behavior
- One primary attack per weapon, with buffering; no claim of a bespoke multi-hit combo library. Preserve `CancelAttack()` and `SwingStarted` compatibility where needed; add explicit read-only attack/phase data for the new player presentation.
- Tune windup/contact/recovery against actual retargeted clip poses, not the current 0.44-second procedural swing. Use normalized per-attack contact windows, playback multipliers, explicit lunge and optional extra recovery. Preview contact frames before selecting final timings.
- Prefer one gameplay-owned attack timeline driving both Animator playback and hit-window sampling. Do not depend on vendor animation events for damage; inspected primary combat clips have no events. Scan all selected clips before wiring.
- Do not speed every animation up to match the old short sword timing. Initial damage per hit and cooldowns should be chosen after contact validation so slower heavy weapons are viable without becoming strictly better than sword.
- Weapon contact follows animated hand sockets. Greatsword samples along the blade; hammer samples the head, not its handle; polearm samples its appropriate tip/blade segment; shield bash samples the shield face. Preserve walls, team checks, one damage registration per target per swing, and bounded sampling.
- Guard is sword/shield only, frontal 120-degree horizontal coverage with source-position checks when available; unblockable/environmental/unknown-direction damage is not reduced. Baseline damage reduction 50%, no stamina system. Guard is unavailable during attacks, bash, airborne movement, dash, or UI. Guard cannot reduce damage to zero and retains existing invulnerability semantics.
- No dedicated block clip was found. Use a masked masculine one-handed combat idle for the initial guard pose, validate shield placement, and explicitly report this approximation. If it cannot produce a readable pose, stop and request a suitable masculine guard clip rather than silently introducing female or generated animation.
- Shield bash is a separate Q action using the provided shield attack, a short contact range and cooldown; it cannot overlap sword attack or guard. Guard and bash remain grounded-only. It reuses normal damage/knockback behavior, without changing the enemy FSM.
- Keep current camera-relative movement, double jump, bunny-hop momentum, and airborne dash. No global movement penalties or lock-on system. Root motion remains disabled; the current CharacterController owns position/rotation. Attack-facing is captured at start so contact does not rotate abruptly during a swing; movement still runs, and normal movement-facing resumes on exit. Dash cancels attack/guard; death/disable/respawn clears all pending windows and inputs.
- Primary attacks are permitted on the ground and in midair for all four weapons, including ascent, descent, and ground-to-air/air-to-ground transitions. Changing grounded state alone must not cancel a primary swing. Active dash still interrupts attacks; attacks can resume in midair when dash ends.
- Upper-body attack layers play over ground locomotion or a static masculine airborne lower-body pose. Hold-pose layers relinquish ownership while attacks play. This pack contains no dedicated jump/dash clips: preserve those mechanics without claiming such clips exist. Do not freeze the entire Animator in midair; freeze only the lower-body fallback state, leaving upper-body attack/reaction playback and the gameplay timeline intact.
- Player damage reaction uses `HumanM@CombatDamage01` only for accepted hits, cancels active contact, and never replaces motor ownership. Player death currently triggers immediate `LevelSession.Respawn`; retain that behavior rather than adding a new death delay. Male death clip may be wired for a terminal state but is not promised to play before an immediate respawn.

### Checkpoint selection and persistence
- Add reusable loadout interaction zones at existing checkpoints and `StartSpawn` in both levels. The current `Checkpoint._reached` flag suppresses repeat trigger entry logic; keep checkpoint saving intact and implement separate repeatable interaction occupancy.
- E opens loadout only when the living, grounded player is inside a loadout zone, not attacking/dashing, and the associated encounter is not active. Associate zones with the relevant room and use its existing runtime status; inspect that status API before integration. Leaving/losing eligibility before opening invalidates the prompt.
- Opening UI cancels combat and pauses the single-player simulation. Input readers explicitly suppress gameplay callbacks while UI is open; setting `Time.timeScale` to zero alone is insufficient. Restore the previous time scale and cursor state on every close, disable, and scene-change path. Menu/escape behavior must not leave an orphaned pause state.
- Apply equips a single main weapon and optional shield, applies one perk, updates presentation/contact data, and saves the loadout. Cancel discards pending changes. Failed persistence reports an error and leaves the menu open without silently claiming a saved build.
- All builds remain equipped through death/respawn, F5 saving, Continue, level transition, and return to menu. Reset Save returns to sword/shield and default perks.
- Add version-2 save fields: stable weapon ID plus per-weapon perk IDs. Read and migrate valid version-1 saves with default selections, preserving pose and completed levels. Unknown/missing IDs fall back safely; unsupported future save versions remain rejected.
- Update `SavePose` and loadout writes so pose saves do not overwrite current loadout and loadout writes do not erase pose/progress. Use one merged data representation and the existing atomic write strategy. First loadout access follows `LevelSession` restore/startup ordering, not competing `Awake` reads.

## Controls and Input Methods
Verified Project Settings `activeInputHandler = 1` (New Input System). Existing `PlayerInputReader` uses event-driven, code-created `InputActionMap`; extend this pattern rather than introducing polling or a competing player input framework.

| Input | Action |
|---|---|
| WASD / mouse | Existing movement / camera |
| Space / Left Shift | Existing jump / airborne dash |
| Left mouse | Primary melee attack |
| Right mouse held | Sword/shield guard only |
| Q | Sword/shield bash only |
| E near checkpoint/start | Open loadout |
| Escape | Close loadout first; otherwise preserve existing cursor behavior |
| F5 / Tab | Existing save / main menu; gate/reroute cleanly while loadout is open |

Guard release must be handled via action canceled callbacks; event subscriptions, pressed state, and UI blocking reset on disable/focus loss. Use the existing uGUI EventSystem with a compatible Input System UI module; inspect and correct scene wiring only where necessary. No controller/mobile controls added in this task.

# UI
Use existing screen-space-overlay uGUI/Canvas and existing project fonts/styles. Do not replace the main menu or add a second UI framework.

```text
Gameplay HUD
  HP: current / max                Weapon: Sword + Shield | Duelist

  [Near eligible checkpoint] E — Change weapon build

Paused checkpoint overlay
  WEAPON BUILD                                       [Esc / Close]
  [Sword + Shield] [Greatsword] [Warhammer] [Polearm]
  Selected weapon role + mesh thumbnail or text fallback
  Damage | Reach | Recovery | Guard/Bash (where applicable)
  PERK (choose one)
  (●) Duelist      Faster sword, lower damage
  ( ) Bulwark      Stronger guard, lower sword damage
  ( ) Shieldbreaker  Stronger bash, longer bash cooldown
  [Cancel]                                      [Apply & Save]
  Save error/status message
```
Buttons use explicit selected states and readable labels; explanations show tradeoffs rather than only a damage number. Scale layout to the existing small landscape resolution and 1080p; preserve HP readability. No generated icon set is required: use text fallback if thumbnails are not already available. Focus opens on current selection, Escape closes, click does not leak into an attack or consume the first gameplay click after cursor relock.

# Key Asset & Context
## Verified architecture and risks
- `Assets/Prefabs/Player/Player.prefab` is consumed by `Level_01.unity` and `Level_02.unity`; loaded Level 02 uses that prefab.
- Visual `ArmoredSkeletonVisual` has an existing valid Humanoid Animator, male skeleton Avatar, and root motion disabled. No new mesh/rig/Avatar is needed.
- `Assets/Models/Player/SkeletonPlayer.controller` contains eight EMPTY legacy states; visible motion currently comes from procedural code, not real clips.
- `SkeletonAnimatorBridge.LateUpdate()` overwrites hips, legs, arms, and grip orientation every frame. Remove this component from the PLAYER prefab and replace it with a player-only bridge. The shared bridge remains untouched for basic enemies.
- `PlayerCombat` indexes `_swings[0]`, manually rotates its socket, and exposes `IsActive`, `SwingStarted`, `CancelAttack()`. Manual socket rotation must stop for imported player attacks. Refactor safely, retaining existing external contracts.
- `SwordHitbox` is shared by players/enemies. It supports swept base/tip capsules in `LateUpdate`, teams, arc restrictions, and wall linecasts. Favor a new player-only configurable contact component to avoid altering enemy defaults. Frame sampling order must follow Animator evaluation; no procedural bridge may overwrite those poses afterward.
- All inspected attack/idle clips are real Humanoid clips; attacks are non-looping, idles/run are looping. They contain root curves even on non-`[RM]` filenames: root-curve presence does not prove in-place playback. Inspect import bake settings and verify visual/root displacement in Play Mode.
- Male locomotion has eight run directions and six strafe-run directions, with separate `[RM]` variants. Use non-`[RM]` assets and local velocity blend parameters appropriate to the current turn-to-move motor; do not add camera-facing strafing just to use every clip.
- Demo male polearm combat controller incorrectly references `Animations/Female/Combat/HumanF@Death01.fbx`. Do not copy demo controllers unchecked.
- Hand-only demo layers use gender-neutral `Human@ObjectGripHands01`; under the strict masculine-only requirement, do not use that clip. Derive any required hand pose from explicitly `HumanM@` clips through hand masks, and use male `HumanM@WeaponHold2H01` / `HumanM@WeaponHoldPolearm01` where appropriate.
- Existing HP/main-menu UI is uGUI with TMPro labels. Extend the existing fonts, Canvas, and interaction conventions, with no font/atlas rework.
- Existing tests are isolated EnemyAI test asmdefs with reflection-based access to gameplay in `Assembly-CSharp`; do not restructure runtime assemblies to add weapon tests. Domain Reload was recorded as disabled in the earlier plan; recheck before testing and report limitations.
- `DungeonUpgradeBuilder.cs` writes/rebuilds player prefabs/scenes. Do not run it; document that it can overwrite the new player/build setup.

## Explicit animation allowlist
Use exact embedded clip names and their matching `.fbx` paths under the roots above:
- `Male/Combat/1H/HumanM@Attack1H01_R.fbx`, `HumanM@CombatIdle1H01.fbx`.
- `Male/Combat/2H/HumanM@Attack2H01.fbx`, `HumanM@CombatIdle2H01.fbx`.
- `Male/Combat/Polearm/HumanM@AttackPolearm01.fbx`, `HumanM@CombatIdlePolearm01.fbx`.
- `Male/Combat/Shield/HumanM@AttackShield01.fbx`.
- `Male/Combat/HumanM@CombatDamage01.fbx`, `HumanM@CombatIdle01.fbx`, `HumanM@Death01.fbx`.
- `Male/Idles/HumanM@Idle01.fbx`.
- Appropriate `Male/Movement/Run/HumanM@Run01_*.fbx` and non-RM masculine strafe clips only if needed by the existing motor.
- `Masked Poses/HumanM@WeaponHold2H01.fbx`, `HumanM@WeaponHoldPolearm01.fbx`.
- No `HumanF@`, `/Female/`, gender-neutral `Human@`, or `__preview__` animation references in any player controller, override, blend tree, or pose asset.

## Files/assets to create or modify
**Modify:**
- `Assets/Scripts/Player/PlayerCombat.cs`: profile-based attack timeline, contact windows, shield action, guard coordination, interruption/reset API; retain external compatibility.
- `Assets/Scripts/Player/PlayerInputReader.cs`: guard press/release, bash, interact, UI-close events and gameplay-input blocking; preserve existing bindings.
- `Assets/Scripts/Player/PlayerController.cs`: small presentation API for vertical velocity/air state as needed, attack-facing ownership and dash cancellation hook; preserve numerical movement settings.
- `Assets/Scripts/Player/PlayerHealth.cs`: guard filtering before accepted damage, an accepted-hit notification for reaction, preserving HP/invulnerability/death behavior.
- `Assets/Scripts/Systems/GameData.cs`, `SaveSystem.cs`, `LevelSession.cs`: version migration, loadout persistence/restore ordering and pause cleanup.
- `Assets/Models/Player/SkeletonPlayer.controller`: replace player-only empty-state graph with locomotion, holds, attack/shield/hit reaction, airborne/dash pose states and interruption transitions; no enemy controller modifications.
- `Assets/Prefabs/Player/Player.prefab`: remove player procedural bridge, add build/presentation/contact/guard components, hand-following sockets, defaults; preserve armor/capsule/Avatar.
- `Assets/Scenes/Level_01.unity`, `Level_02.unity`: start/checkpoint loadout zones, HUD/overlay prefab wiring, compatible UI events. Inspect instance overrides before applying prefab changes. No geometry/NavMesh/AI/lighting edits.

**Create:**
- `Assets/Scripts/Combat/WeaponDefinition.cs`: ScriptableObject definition with stable ID, class, visual references, hand offsets, exact attack/idle/hold clips, timing/contact geometry, damage/knockback/lunge, guard/bash configuration, and three perk definitions.
- `Assets/Scripts/Player/PlayerWeaponBuild.cs`: four-definition catalog, current/remembered perk selections, safe equip and effective-stat computation, save state mapping.
- `Assets/Scripts/Player/PlayerAnimatorBridge.cs`: Animator-only player presentation and hold-layer ownership, no blanket bone resets/manual swing rotation.
- `Assets/Scripts/Combat/PlayerMeleeHitbox.cs`: player-only contact geometry, late-frame swept samples, walls/team/dedup behavior following `SwordHitbox` conventions; no enemy hitbox rewrite.
- `Assets/Scripts/Combat/PlayerGuard.cs`: eligibility/frontal reduction, guard transitions and shield-bash coordination.
- `Assets/Scripts/Systems/WeaponLoadoutZone.cs`: repeatable trigger occupancy, checkpoint/start identity, encounter eligibility, selected gizmos.
- `Assets/Scripts/UI/WeaponLoadoutUI.cs`: weapon/perk selection, pending state, Apply/Cancel, pause/focus/cursor/input lifecycle, HUD and prompt refresh.
- `Assets/Data/Weapons/{SwordShield,Greatsword,Warhammer,Polearm}.asset`.
- `Assets/Prefabs/Weapons/{PlayerSword,PlayerShield,PlayerGreatsword,PlayerWarhammer,PlayerPolearm}.prefab`, with configured contact markers.
- `Assets/Models/Player/Masks/` for project-owned upper-body/arms/hands masks; player pose/override assets under `Assets/Models/Player/` only if necessary.
- `Assets/Materials/Weapons/` for URP-compatible material copies as required.
- `Assets/Prefabs/UI/WeaponLoadout.prefab` (overlay, HUD/prompt additions).
- `Assets/Tests/Editor/PlayerWeaponBuildTests.cs`, `Assets/Tests/PlayMode/PlayerWeaponBuildTests.cs` and dedicated test asmdefs following the existing no-runtime-restructuring pattern.

**Read-only/preserve:** vendor animation/model/imported material assets, `SkeletonAnimatorBridge.cs`, `SwordHitbox.cs`, all enemy prefabs/controllers and navigation. If bake settings require changes, prefer project-owned animation copies; inspect their origin dependencies and report before expanding the vendor modification scope.

**Dependency/impact checks:** available read-only AssetDatabase dependency queries verified the player prefab/controller consumers and shared enemy bridge. Before edits, repeat dependencies and dependents for each changed script, controller, scene, save/UI asset, and referenced model; scan script call sites as serialization does not capture all code dependencies. Do not assume dependency queries reveal runtime consumers automatically.

# Implementation Steps
1. **Baseline and impact.** Inspect Level 01 player overrides, all checkpoint/start positions and encounter status API, both scene Canvases/EventSystems/input modules, player armor bone bindings, existing save call sites, and editor reload/test settings. Record current gameplay values and compatible test workflow. Do not run scene builders. Dependencies: none.
2. **Retargeting proof before combat rewrite.** On a controlled player test instance after approval, preview allowlisted male idle/run/1H/2H/polearm/shield clips on the existing Avatar with procedural player posing disabled. Confirm foot height, hands/grips, root displacement, mesh proportions and actual contact trajectories. Establish masks/hold ownership and precise timing windows. Stop and report missing/unsuitable roles rather than generating or using female clips. Dependencies: Step 1.
3. **Definitions and build state.** Implement `WeaponDefinition`, four assets, three perks each, stable ID validation and `PlayerWeaponBuild` with effective-stat derivation and safe equip preconditions. Create five weapon wrappers with material copies and contact markers based on Step 2. Dependencies: Steps 1–2.
4. **Player Animator graph and bridge.** Replace the player-only empty controller with masculine locomotion/hold/attack/air/dash/hit states. Use existing Humanoid Avatar, root motion disabled, and a new player-only bridge. Remove `SkeletonAnimatorBridge` only from player prefab; never disable it on enemies. Validate graph/clip allowlist before integrating attack gameplay. Dependencies: Steps 2–3.
5. **Attack timeline and animated contact.** Refactor `PlayerCombat` to use profile timing, attack type, normalized active window, guard/buffer rules and cancellation. Add player-only hitbox with per-weapon geometry; stop rotating weapon sockets procedurally. Preserve `LevelSession.CancelAttack` integration, walls/team checks, one hit per target, bounded temporal sweeps, and current motor ownership. Add minimal attack-facing/dash hooks. Dependencies: Steps 3–4.
6. **Sword/shield defense.** Extend input callbacks for guard/bash; implement guard eligibility/source-angle filtering, accepted-hit reaction notifications, bash cooldown/contact and pause/focus cleanup. Test damage reduction before any UI integration, using the masculine idle-derived guard pose. Dependencies: Steps 4–5.
7. **Save migration and lifecycle.** Introduce version 2, migrate valid version 1, validate IDs, preserve pose/completion fields, and restore builds in coordinated `LevelSession` startup. Ensure reset/default, respawn and transitions preserve or reset selections correctly. Test file failure behavior without overwriting the user's real save. Dependencies: Steps 3, 5–6.
8. **Checkpoint UI and world wiring.** Implement repeatable zones at start/checkpoints, encounter eligibility, E prompt, overlay, perk selections and Apply/Cancel. Extend input gating and pause/cursor cleanup. Configure both levels and reuse current Canvas/fonts/UI module. Do not couple repeatable access to `Checkpoint._reached`. Dependencies: Steps 1, 6–7.
9. **Balance/visual pass.** Tune each weapon's hit rate, damage, contact envelope, knockback, guard and perks against basic/brute/flying encounters while preserving AI. Verify greatsword versus hammer distinction despite shared clips, polearm close-range limitations and readable shield pose. Compare effective DPS and risk/coverage, not just raw damage. Dependencies: Steps 5–8.
10. **Regression and acceptance report.** Run new deterministic tests, supported Play Mode tests and existing enemy tests; manually validate both levels, save migration, focus loss, scene transitions and movement. Windows build smoke test if build tools/environment permit. Report actual automatic/manual checks separately and list any animation-role limitations. Dependencies: Steps 1–9.

# Verification & Testing
- **Animation authenticity:** every clip loads, `humanMotion == true`, correct loops, no preview/female/gender-neutral clips recursively across layers/overrides/blend trees/pose sources. Specifically catch the polearm demo female-death reference.
- **Retargeting:** no new rig/Avatar; armor follows bones, feet grounded, no double hip offset, no procedural arm/grip overwrite, no root-motion drift or position snap after attack/respawn.
- **Missing roles:** explicitly verify airborne/dash fallback poses and guard approximation; no false claim of supplied jump, dash, block or unique hammer animation.
- **Attack timing:** gameplay window matches visible contact at varied FPS and time steps; hitbox sampled after Animator pose; no missed close-window cleanup when a frame crosses window boundaries; no damage in windup/recovery or after cancel.
- **Geometry and damage:** sword/greatsword blade, hammer head, polearm contact and shield face; friendly-fire/self-hit excluded, walls/gates block, multiple colliders produce one hit per target per swing, valid multi-enemy cleaves remain possible, no giant invisible sphere around hammer/polearm.
- **Perks:** exactly one per weapon, selections remembered, changing repeatedly never stacks stats, tradeoffs clamp safely, invalid IDs/defaults handled, definition assets immutable at runtime.
- **Guard/bash:** front/side/back attacks, zero/unknown damage origin, environmental damage, dead/invulnerable player, hold release/focus loss, bash cooldown, no simultaneous attack/guard, grounded-only defense, correct perk changes. Accepted-hit reaction never triggers for rejected/invulnerable hits.
- **Movement:** camera-relative turning, collision, bunny-hop speed cap, double jump, airborne dash, momentum, landing and respawn remain functional; primary attacks work during ascent/descent and survive grounded-state transitions; attack-facing is released after every genuine interruption.
- **Loadout eligibility:** start available, every checkpoint repeatable after first activation, outside zone/in active associated encounter/air/dead cannot open; Apply/Cancel clear pending state, selection focus and low-resolution layout work.
- **Pause/input lifecycle:** no attacks/jumps/saves queued by UI clicks, held guard cancels, Escape closes overlay before cursor unlock, Tab/menu and scene changes restore time scale, repeated open/close does not duplicate callbacks, application focus loss safe.
- **Persistence:** valid v1 saves retain pose and completion with default build; v2 round trips all selections; unknown fields/IDs, malformed JSON, unsupported future version, file write failure, F5, checkpoint save, death, Continue, level transition and Reset Save tested. Use test temp paths/backups, never destroy the user's real save.
- **Regression:** basic enemy shared bridge/hitbox and all existing AI tests unchanged; room clearing/gates/checkpoints still work; no NavMesh rebake, character duplication, new compiler errors, missing refs or pink new weapons.
- **Acceptance:** both levels use only masculine player clips, all four builds equip correctly at safe zones, each offers three exclusive perks and a distinct tactical role, sword/shield guard/bash function, and selections persist. Document shared two-handed attack and unsupported animation roles plainly; no unverified claims of runtime success.

---

# Follow-up: Aerial Combat, Momentum Damage, Shield Fit & Basic VFX

This is the current follow-up scope. Preserve the installed weapon/loadout systems; do not regenerate levels or rerun the earlier enemy-AI task. The revised airborne rules above supersede the original no-air-attacks restriction. Prior verification is historical, not proof that these changes work.

# Project Overview
- **Game Title:** `test`; unchanged.
- **High-Level Concept:** Restore the action-platformer's aerial melee freedom, reward horizontal momentum with capped bonus damage, and improve combat readability with a properly mounted shield, red impact particles and airborne dash streaks.
- **Players:** Single player versus existing AI.
- **Inspiration / Reference Games:** None specified; preserve current action-platformer movement.
- **Tone / Art Direction:** Existing low-poly armored skeleton and dungeon; small stylized red blood-like bursts and pale cyan/white wind streaks. No gore meshes, persistent decals or new character/animation generation.
- **Target Platform:** Windows standalone, Unity 6000.6.9f1.
- **Screen Orientation / Resolution:** Existing landscape and responsive Canvas; unchanged.
- **Render Pipeline:** Existing URP `PC_RPAsset`; simple compatible unlit transparent particle materials, no post-processing or VFX Graph package requirement.

# Game Mechanics
## Core Gameplay Loop
Build horizontal momentum through running, bunny hopping and air movement → strike enemies on the ground or in midair → see a brief red burst on a real damaging hit → dash through the air with readable directional streaks → return to checkpoint loadout experimentation. Movement mastery increases damage, but weapon roles and perks remain meaningful.

### Confirmed momentum rule
The user selected **Moderate momentum bonus**:
- Measure `PlayerController.HorizontalVelocity.magnitude`, not total 3D velocity or raw input.
- Damage multiplier is `1 + 0.5 * Clamp01((speed - 8) / (20 - 8))`.
- At 0–8 units/s: 1.0× damage; 14 units/s: 1.25×; 20+ units/s: 1.5×.
- Apply after existing weapon/perk damage, including shield-bash base damage. Do not modify attack speed, knockback, guard reduction or cooldowns.
- Snapshot once when the attack starts, before that attack's own lunge. All enemies hit by a swing receive the same damage multiplier. Vertical falling speed cannot inflate damage.
- Serialize threshold, cap and maximum bonus for tuning, with validation and a testable calculation helper; do not mutate weapon definition assets at runtime or stack modifiers across equips.
- Communicate these defaults in the verification notes; no new HUD/menu or save-schema changes are required.

### Aerial attacks
- Separate general combat availability (living, enabled, unblocked, not paused/dashing) from grounded-only defense eligibility.
- All four primary attacks may begin and continue during ascent, descent, jumping off ledges, or landing. Maintain existing buffering, attack-facing, contact windows and one hit per target per swing.
- Guard and shield bash remain grounded-only. Active dash still cancels attacks/guard; a new primary attack may start in midair after dash ends.
- Keep the existing masculine upper-body attack clips and static lower-body airborne pose. Remove global midair Animator freezing and repeated ground/air state resets that interfere with attack ownership. Gameplay movement remains CharacterController-owned with root motion disabled.
- Retain existing attack lunge behavior; snapshot speed before lunge so it does not increase the same swing's damage.
- Preserve cancellation on accepted damage, death, disable, respawn, UI/input clear and active dash. Grounded-state changes alone are not a cancellation reason.

### Blood-like hit feedback
- Brief red particle burst at the actual enemy contact point, emitted only after confirmed positive damage, including a killing blow and valid shield bash.
- No blood on misses, walls, friendly/self contact, duplicate colliders or rejected damage. Use the existing enemy health before/after the damage call to confirm acceptance in this game's current enemy API, rather than treating an overlap or attack button as a hit.
- Preserve current team, arc, wall and dedup checks. Capture hit position and direction before damage/knockback can move or disable the target.
- This is visual feedback only: no bleed damage-over-time or status effect.
- Initial visual target: roughly 10–14 small red droplets, 0.2–0.45-second lifetime, short directional spray with mild gravity. Tune against the dungeon camera so it reads as an impact, not a large red fog cloud.
- Use a bounded, prewarmed pool of particle bursts with world-space simulation; clear/recycle safely on respawn/disable/scene change. Avoid Instantiate/Destroy on every successful hit.

### Air-dash feedback
- Small cyan/white wind streaks emitted behind the moving player while `PlayerController.IsDashing` is actually true; optional brief start burst within the same effect.
- Drive effects from accepted dash state, not raw Shift input, so rejected ground/cooldown/no-charge attempts produce no VFX.
- Orient from actual horizontal dash velocity, not necessarily player facing; keep emitted particles in world space so a short fading trail remains behind.
- Stop emission at dash end, landing/cancel, death, respawn, disable or focus loss; clear particles on teleport/respawn so no trail connects distant positions. Pause must freeze rather than continuously spawn effects.
- Existing dash speed, duration, charges and cooldown remain unchanged.

### Shield mounting
- Fit the current Polytope shield to the skeleton's left hand/forearm so its broad face presents as a vertical defensive surface, not a horizontal platter.
- The mesh lies in local X/Y with a local +Z face normal. Inspect the native `PT_Left_Hand_Shield_slot` as a reference, but calibrate offsets on the actual masculine idle, locomotion, guard and bash poses; do not assume a guessed Euler rotation fixes every pose.
- Prefer a stable rig-relative mounting correction and a project-owned visual/contact wrapper. Avoid forcing the shield to face world-forward every frame, which would fight the animation.
- Rotate/reposition shield-face contact markers with the visible mesh. Verify both the standalone wrapper and the already-installed player visuals, which may be embedded/unpacked copies rather than automatically inheriting wrapper edits.
- Preserve shield dimensions, left-hand animation, armor, right-hand weapons and the existing frontal-guard mechanics.

## Controls and Input Methods
No new controls. Preserve the existing event-driven New Input System reader: LMB attacks now also work in midair; RMB guard and Q bash remain grounded-only; Shift remains airborne dash; E loadouts remains grounded-safe-zone only.

# UI
No new UI screens or controls; preserve the installed HUD and loadout overlay.

```text
In gameplay:
  Armored player [vertical shield at left forearm]
       melee contact → small red impact burst at enemy
       airborne dash → short pale streaks trailing dash direction
  Existing HP / weapon-perk HUD stays unchanged
```
Visual effects must not obscure targets, telegraphs or HP text. Momentum damage is an underlying combat modifier, not a screen-covering effect.

# Key Asset & Context
## Verified current causes and wiring
- `PlayerCombat.CanAct` currently requires `_motor.IsGrounded`; `Update()` cancels the attack whenever that shared condition fails. This directly blocks aerial attacks and cancels a swing when leaving the ground.
- `PlayerAnimatorBridge.Update()` sets the entire Animator speed to zero in midair and repeatedly sets `_lastWeapon = -1`; correcting combat eligibility alone would leave fragile aerial presentation.
- `PlayerMeleeHitbox.Contact()` already deduplicates targets and checks teams/arc/walls, but re-derives bash damage directly from the definition. Pass the resolved, speed-adjusted per-swing damage through the attack/contact API so primary and bash damage use the same snapshot contract.
- Player prefab has no ParticleSystems and no existing player blood/dash effect prefabs were found under `Assets/Prefabs`.
- `LeftShieldSocket` is under `PT_LeftHand`, position `(0, 0.07, -0.08)`, rotation approximately `(21.05, 226.63, 304.46)`; a native `PT_Left_Hand_Shield_slot` also exists with different offsets. Current shield visual has identity rotation beneath the socket.
- `PlayerShield.prefab` markers are `(0,-0.18,0.07)` / `(0,0.18,0.07)` under the wrapper, matching the shield's local face. Any mesh correction must preserve marker alignment.
- AssetDatabase inspection confirms affected player scripts/controller/shield wrapper flow into the player prefab and both level scenes. Serialization dependency queries do not capture every code caller; inspect call sites before edits.
- Domain Reload is currently disabled. Previous temporary permission was for prior testing; if fresh runtime testing requires changing it, request permission and restore settings/save bytes afterward.
- Earlier full runtime greatsword test remained uncertified despite isolated geometry passing. Recheck all four full attack timelines under the revised airborne-safe cancellation logic; do not assume this resolves that separate interruption.

## Files/assets
Modify:
- `Assets/Scripts/Player/PlayerCombat.cs`: aerial eligibility, defense split, speed snapshot/calculation, resolved contact damage, optional explicit interruption diagnostics.
- `Assets/Scripts/Player/PlayerAnimatorBridge.cs`: state/layer ownership across air/ground transitions without freezing the whole Animator.
- `Assets/Scripts/Combat/PlayerGuard.cs`: use explicit grounded defense eligibility after the shared `CanAct` change.
- `Assets/Scripts/Combat/PlayerMeleeHitbox.cs`: resolved damage contract and confirmed-damage hit feedback notification, preserving sweeps/teams/walls/dedup.
- `Assets/Scripts/Player/PlayerController.cs`: add a small dash-state transition notification only if needed; otherwise observe existing state with the VFX driver. Do not change numerical movement tuning.
- `Assets/Scripts/Systems/LevelSession.cs`: VFX reset hook on existing respawn lifecycle only if required.
- `Assets/Prefabs/Player/Player.prefab`: corrected shield mount and VFX driver/effect references; maintain both level consumers and their overrides.
- `Assets/Prefabs/Weapons/PlayerShield.prefab`: shield mesh/contact-marker correction where appropriate.
- `Assets/Models/Player/SkeletonPlayer.controller`: only if the existing static-state/mask configuration needs a small compatibility fix.
- `Assets/Tests/Weapons/Editor/PlayerWeaponBuildTests.cs`, `Assets/Tests/Weapons/PlayMode/PlayerWeaponBuildTests.cs`: momentum boundaries, air attacks, defense restrictions, feedback/lifecycle regressions. Replace the prior assertion that air attacks are unavailable.
- `Assets/Tests/Weapons/Verification.md`: report fresh results and changed airborne behavior accurately.

Create:
- `Assets/Scripts/Player/PlayerCombatVFX.cs`: bounded blood-burst pooling and dash presentation/lifecycle management, following `ActionPlatformer` conventions.
- `Assets/Prefabs/VFX/MeleeBloodBurst.prefab`, `AirDashWind.prefab`.
- `Assets/Materials/VFX/BloodParticles.mat`, `DashWindParticles.mat`; use a suitable existing/built-in particle sprite, or a small project-owned soft-disc texture if required.

Review both level instances; modify scene files only if essential serialized overrides prevent the corrected prefab behavior. Preserve vendor assets, enemy scripts/prefabs, navigation, lighting, saves and existing UI. Perform dependency/dependent impact checks again before actual edits.

# Implementation Steps
1. **Impact and presentation baseline.** Inspect `PlayerGuard`, respawn/input clear consumers, both level overrides, shield pose/mesh axes and existing test code. Record full attack interruption reasons in an isolated, non-colliding test setup. Dependencies: none.
2. **Restore aerial combat and Animator ownership.** Split general primary-attack availability from ground-only guard/bash; remove ground-state cancellation for primary attacks. Keep lower-body airborne pose static while upper-body attack time advances. Verify start-in-air, jump-mid-swing and landing-mid-swing for all four weapons. Dependencies: Step 1.
3. **Implement capped momentum damage.** Add validated 8/20/+50% settings and pure multiplier helper; snapshot horizontal speed before lunge and pass effective damage consistently to contact sampling, including bash. Preserve definition/perk immutability. Dependencies: Steps 1–2.
4. **Correct shield mounting.** Calibrate mesh-relative/native-slot offsets on idle, run, guard and bash poses; update wrapper/player copies and face markers together. Verify the shield is vertical/readable from multiple angles and moves naturally with the hand. Dependencies: Step 1.
5. **Add confirmed-hit red particles.** Author URP particle prefab/material, bounded prewarmed burst pool and hit-info notification after actual damage. Validate miss/wall/duplicate/rejected/killing-hit behavior before tuning appearance. Dependencies: Steps 2–3.
6. **Add actual-dash wind effects.** Author short wind-streak effect and connect accepted dash state/direction, emission stop and cleanup. Preserve motion/cooldowns; connect existing respawn lifecycle without duplicating player movement ownership. Dependencies: Steps 1, 5.
7. **Regression and visual acceptance.** Update/run deterministic tests, then fresh supported runtime checks and screenshots for air hits, all weapon timelines, shield idle/guard/bash and blood/dash VFX in both levels. Protect original saves and editor settings; report automated versus manual verification and unresolved failures separately. Dependencies: Steps 2–6.

# Verification & Testing
- Momentum: 0/8/14/20/above-cap speeds produce 1.0/1.0/1.25/1.5/1.5 multipliers; vertical speed has no effect; invalid tuning is handled; perks and bash compose once; own lunge cannot change the same attack's snapshot.
- Aerial primary attacks: ascent, descent, double jump, ledge drop, landing during windup/contact/recovery and all four weapons. Animator upper body visibly advances in air; body/root do not snap; valid damage and one hit per target still register.
- Restrictions: ground-only guard/bash; active dash interrupts attack and clears hitbox; primary attack available again after dash; UI/dead/disabled/focus-clear still block or cancel appropriately.
- Blood: one brief burst per confirmed enemy hit, including lethal hit; none on misses, walls, friendly/self contact, duplicate colliders or rejected damage; impact point stays on target surface and pool size remains bounded.
- Shield: front/side views of idle/run/guard/bash; broad face is vertical/readable, handle attaches plausibly, no torso clipping or sliding, corrected face contact follows bash and guard behavior remains unchanged.
- Dash: effect only for accepted airborne dash, correct trailing direction during lateral/backward movement, no ground/cooldown/no-charge bursts, emission ends with dash, clean death/respawn/teleport/disable/focus loss, no persistent trails across scenes.
- Performance/rendering: no per-hit allocation/spawn churn, bounded particles and pooling, no pink materials, appropriate transparency and lifetime, no unnecessary post-processing or package additions.
- Regression: movement values, jumps, dash charges, bunny-hop cap, loadouts, save migration, encounter gates and all enemy behavior remain unchanged. Revisit the previous greatsword runtime interruption with actual evidence.
- Acceptance: both levels support visible midair primary melee attacks, confirmed red impact bursts, the selected moderate speed bonus, a correctly presented shield and readable air-dash wind VFX. Do not mark unrun/failed runtime checks as passed.

## Recovery checkpoint — verified after the interruption
The baseline descriptions above record the original causes; the following is the current saved implementation state. Resume without reverting or duplicating these completed edits.
- **Aerial eligibility implemented, verification pending:** `PlayerCombat.CanAct` no longer requires grounded state, `CanDefend` explicitly requires it, primary attacks survive ground-state changes, and bash/guard remain grounded-only.
- **Animator ownership implemented, verification pending:** `PlayerAnimatorBridge` now changes the base state only on transitions using `_lastBaseState`; the global Animator speed is 1 in midair. Existing airborne/dash states supply the static lower-body fallback.
- **Damage snapshot foundation implemented, multiplier not implemented:** `PlayerMeleeHitbox` has `_damage`, `DamageSnapshot`, and `SetDamageSnapshot(float)`. `BeginSwing(bool)` initializes existing base/perk damage; contact consumes `_damage`. `PlayerCombat.TryAttack` still does NOT calculate a speed bonus or call `SetDamageSnapshot`, so current damage is not momentum-scaled. Complete the helper/settings and call the setter AFTER `BeginSwing` so its default initialization does not overwrite the resolved bonus.
- **Shield unchanged:** `LeftShieldSocket` still has the original position `(0,0.07,-0.08)` and approximate Euler rotation `(21.05,226.63,304.46)`. The mounting correction has not been made.
- **VFX not created:** player prefab has zero ParticleSystems, no `PlayerCombatVFX` component, and no `MeleeBloodBurst` / `AirDashWind` assets were found.
- **Remaining execution order:** complete Step 3 momentum wiring → Step 4 calibrated shield fit → Steps 5–6 confirmed-hit blood pooling and actual-dash wind → Step 7 tests, screenshots, cleanup and accurate verification report. Inspect relevant dependencies/call sites before each remaining edit.
- Do not claim the recovered code is runtime-verified. Preserve the existing save and editor settings during fresh testing; request temporary Domain Reload permission if the chosen runtime test workflow needs it.

---

# Current Scope: Imported Dungeon Assets, Tactical Brute & Demo Skeleton Replacement

This section is the current implementation scope. Earlier sections are historical context, not instructions to rerun their implementations. Reinspect actual state before execution: both levels now reference player weapon clips and blood/dash VFX, so the earlier recovery notes are stale in at least that respect. Preserve installed player features. This task explicitly permits level geometry, navigation, enemy presentation and encounter changes previously excluded by older tasks.

# Project Overview
- **Game Title:** `test`; unchanged.
- **High-Level Concept:** Revamp the existing third-person dungeon action-platformer with authored, visually distinct dungeon encounters. New modular environments create tactical routes and opportunities for aerial movement; an animated brute and replacement skeleton melee variants make encounters more readable and varied.
- **Players:** Single player versus AI.
- **Inspiration / Reference Games:** None specified; retain the existing game's movement-first identity, rather than imposing a Souls-style overhaul.
- **Tone / Art Direction:** Decrepit stone dungeon, cells, arches, pillars, stairs and enclosed ceilings; retain the armored skeleton player and current textured PopolBeast brute where retargeting succeeds. The imported dungeon has a more textured look than the old blockout; harmonize material brightness and practical lighting without replacing the player art.
- **Target Platform:** Windows standalone, Unity 6000.6.9f1.
- **Screen Orientation / Resolution:** Existing landscape settings; unchanged. Validate existing small-window layout and 1920×1080.
- **Render Pipeline:** Verified URP `PC_RPAsset`, URP 17.6.0; no pipeline/package upgrades.

**Confirmed user choices:** redesign within existing progression; use the skeleton demo for now; animated tactical brute.

**Approaches considered:**
1. **Selected: substantial room redesign within progression anchors.** Rebuild spatial composition, paths and encounter staging inside existing room/checkpoint boundaries. Supports MDA challenge/exploration aesthetics and SDT competence/autonomy through readable threats and alternate approaches, while reducing save/gate regression risk.
2. **Complete layout/progression overhaul.** Greater freedom for nonlinear exploration, but demands checkpoint/progress migration, broader encounter-bound changes and substantially more testing. Not selected.
3. **Light visual refresh.** Lowest risk but mostly cosmetic, with insufficient improvement to the user's level-design goal. Not selected.

# Game Mechanics
## Core Gameplay Loop
Enter a room → read its landmark, patrols and attack lanes → choose a direct route or an alternate flank/elevated approach → build movement momentum and fight → exploit committed brute attacks and skeleton recovery → clear all assigned enemies → cross the existing exit and checkpoint → encounter a new spatial challenge. Alternate routes remain inside the encounter rather than bypassing room-clear requirements.

### Level-design rules
- Retain `Level_01`'s three rooms and `Level_02`'s four rooms, their order and scene transitions. Preserve start/checkpoint/goal anchors, safe loadout zones, exit planes, and broad encounter bounds.
- Preserve the forward-Z progression assumption: `EncounterRoom.OnRespawn()` currently infers cleared rooms from player Z versus `_exitZ`. Side loops must rejoin before the same exit; no backward progression, cross-room shortcuts or upper routes bypassing closed gates.
- Keep a safe lane around existing checkpoint and manual-save-critical anchor positions. Level redesign can invalidate arbitrary F5 poses; include explicit saved-pose safety validation described below, not a claim that unchanged checkpoints alone guarantee save compatibility.
- Make each room distinct in silhouette, route choice and encounter purpose. Use contrast between spacious combat areas and shorter connecting passages; do not turn every room into a cluttered maze.
- Author a clear main route, one useful flank or elevated route, a visible destination landmark, and an open dodge/recovery area per room. Alternate routes trade speed/positioning for exposure or extra travel; no new loot system is required to justify them.
- Preserve bunny hopping, double jump, airborne dash and all four weapon builds. Dimension ceiling heights, ledges and landings from measured movement/camera envelopes, not an arbitrary prefab height. Use taller vaults over combat/momentum lanes and stairs to enemy-accessible platforms.
- Ground enemies should have complete navigable approaches to relevant combat spaces. Elevated player-only features must not allow trivial permanent melee immunity or leave unreachable enemies required for room clear. Avoid mandatory enemy jumps: no new traversal controller unless separately approved.
- Place sightline blockers intentionally: pillars, cell walls and crates should enable vision-based evasion/flanking without hiding attacks at point-blank range. Keep the brute's active-contact area and all gate/loadout entrances free of clutter.
- Fixed decoration is not a destructible prop, usable ladder, key puzzle, locked-cell mechanic, or simulated chain. Use these assets visually only; do not imply unimplemented interactions.

### Proposed room identities and encounter pacing
These are implementation targets, not claims of already-created layouts. Exact module counts/positions follow the approved graybox and asset-fit pass.

| Level / room | Spatial identity and routes | Encounter goal |
|---|---|---|
| Level 01 / 1 | Cellblock entry: clear central lane, offset cells and a short side loop; broad ceiling over the training combat space | Introduce replacement skeleton contact timing with a small melee encounter, no surprise brute |
| Level 01 / 2 | Storage/work chamber: staggered crate/table clusters, a stair-accessed side dais and two approaches to the main area | Contrast advancing skirmishers with a stationed melee guard; introduce one brute with ample recovery space |
| Level 01 / 3 | Vaulted guard hall: arches/pillars split a direct lane and looping flanks; raised perimeter reconnects by stairs | Combine skeleton pressure with a clearly visible brute; test learned positioning without a narrow-door pileup |
| Level 02 / 1 | Processional hall: alternating pillars, wide movement lane and side alcoves | Reintroduce mixed combat and existing flyer pressure under higher ceilings |
| Level 02 / 2 | Split-height gallery: two stair approaches, upper side walkway and open central floor | Offer elevation/flanking choices while ground melee retains access and the camera can orbit |
| Level 02 / 3 | Cross-vault chamber: broken sightlines at the edges, a broad center and a connected horseshoe route | Vision/investigation play and spatial separation of brute versus skeleton threats |
| Level 02 / 4 | Grand crypt finale: central landmark, generous ring route, raised side platforms and unobstructed exit approach | Culmination using skeleton role mix, brute commitment and existing flyers; avoid merely increasing enemy count |

Start from existing enemy counts rather than multiplying them: Level 01 has 2/4/4 assigned enemies; Level 02 has 4/5/6/6. Replace basic instances with the new roster, retain existing brute/flyer counts initially, then rebalance placements, speeds, timings and count only when measured playtests justify it.

### Animated tactical brute
- **Model-first retargeting:** retain `Assets/Models/Enemies/Brute/PopolBeast.fbx`, `Brute.mat`, its diffuse/normal/AO textures, existing Humanoid Avatar and scale/capsule. Its Avatar is already valid and human; no new rig generation is needed.
- The giant pack contains one real unarmed attack, not a large attack repertoire: `Giant@UnarmedAttack01` (1.967 s). It also provides `Giant@Damage01` (0.967 s), `Giant@Idle01` (2.667 s), idle actions and directional walk/run clips. No giant death clip was found.
- Use non-`[RM]` forward walk for patrol and forward run for pursuit, plus idle and the verified unarmed attack. Add optional idle actions only outside combat; no roar/stun/shockwave mechanic is inferred from an idle-action name.
- After approval, prove retargeting on the current brute with procedural posing disabled. Inspect feet, arm reach, shoulder proportions, hand trajectories and root drift. Clip labels do not prove contact is a ground slam: visually classify the actual attack before selecting the damage shape and telegraph.
- If retargeting is unacceptable after reasonable grounding/presentation corrections, the user permits using the pack's `GiantDummy.fbx` model. Treat it as a documented fallback, validate its rig/materials/scale, and show the appearance change; do not stretch the old textures onto a different UV layout or claim texture preservation.
- Replace `BruteAnimatorBridge`'s per-frame hip/leg resets and two-bone procedural arm pose with Animator presentation. NavMesh/gameplay remain position owners; root motion stays disabled. Do not add a second movement system.
- Keep the hierarchical Idle/Patrol/Alert/Attack AI, finite target memory and legacy `EnemyState` numeric values. Make the brute interesting through a slow patrol, faster visible-target pursuit, range/height/line-of-sight eligibility, readable windup, late-windup facing commitment, one actual-contact window and punishable recovery.
- One gameplay timeline owns attack phase and normalized animation playback. Start the full attack clip at windup; advance it continuously across Windup → Attack → Cooldown rather than restarting it at each legacy phase. Author phase boundaries from the retargeted poses; synchronize telegraph end and contact begin.
- Tune range and movement step to visible reach; remove/reduce the old step if it causes sliding or attacks beyond the hands. Do not create an invisible AoE to make a mismatched clip look like a slam.
- Keep the arm hitbox only if contact matches the selected attack. Sample after Animator evaluation with bounded sweeps and one player hit per swing shared across both arms. On stagger, death, disable or reset close the window immediately.
- Damage animation plays only on accepted hits that enter existing stagger behavior; do not introduce unconditional full attack interruption on every light hit. Death uses an explicitly documented controlled collapse fallback unless a compatible existing clip is verified; no promised giant death animation.

### Replacement skeleton roster: demo-only scope
**Verified limit:** `Assets/DungeonCharacters/Skeletons_demo/` supplies one prefab/model and three clips, not the full advertised skeleton roster. Use it now as requested. Two project-owned melee variants may share the same appearance; they are gameplay variants, not additional imported models.

| Variant | Initial role | Visual/animation constraint |
|---|---|---|
| Dungeon Skeleton Skirmisher | Lower health, quicker pursuit/repositioning, lighter melee and shorter recovery; pressures open lanes | Supplied demo mesh, one-handed idle/walk/attack only |
| Dungeon Skeleton Guard | More durable, slower pursuit and longer attack commitment/recovery; guards a flank or landmark | Same supplied mesh/attack; distinguish by placement and behavior, not invented armor/shield assets |

- Create a shared replacement base prefab and two tuned variants using existing `EnemyController`, `EnemyPerception`, `EnemyPatrolRoute`, kinematic Rigidbody, fitted capsule and NavMeshAgent. Add an Animator bridge for these imported skeletons, not the Polytope procedural bridge.
- Use the **native Generic rig** and matching supplied Generic clips. The prefab has a skinned biped with 24 renderer bones, a Biped hierarchy, no gameplay collider and no runtime controller. The clips report `humanMotion == false`; this is expected for the native Generic path, not evidence they cannot animate their own model.
- Exact clips: `animation/DS_onehand_idle_A.FBX` → `DS_onehand_idle_A` (3.333 s, looping), `DS_onehand_walk.FBX` → `DS_onehand_walk` (1.167 s, looping), `DS_onehand_attack_A.FBX` → `DS_onehand_attack_A` (1.5 s, non-looping). All selected giant and demo clips inspected have no animation events.
- Validate shared skeleton hierarchy/avatar source and attack grip. Inspect whether the supplied weapon is baked into `skeleton_mesh`; do not attach a second sword over an embedded one. Fit project-owned animated contact markers to the visible blade/hand contact.
- Use native walk for locomotion, with bounded playback adjustment; no claim of a supplied run, block, hit-reaction or death clip. Use explicit restrained stagger/death presentation fallback if no compatible role exists.
- Reuse `SwordHitbox` where appropriate, but disable `EnemyController`'s procedural `_weaponSocket` rotation for imported-animation attacks. Preserve existing flying behavior and any legacy consumers through an opt-in animated-attack path.
- Replace every `BasicEnemy.prefab` gameplay instance in both levels, remap `EncounterRoom._enemies`, patrol references, spawn/reset positions and telegraphs before removing old instances. No missing references or count mismatches are acceptable.
- Remove the old basic skeleton **from playable content**. Remove/archive its project-owned prefab/controller only after dependency and runtime-string scans show no consumers, including builder/test code. Do not delete Polytope vendor skeleton assets: the player and possibly flyers still depend on them.
- Full skeleton pack, archers, casters, shield-defense AI and bespoke weapon families are deferred. Importing the complete pack later requires a new asset audit/plan revision, not fabricated roster entries now.

## Controls and Input Methods
No new controls. Preserve the verified New Input System 1.20.1 event-driven player controls: movement/camera, jump/double jump, airborne dash, primary melee, grounded shield defense/bash, checkpoint loadouts, saving and menu controls. No player movement-stat, weapon/perk, save-loadout or UI redesign.

# UI
No new runtime screens, HUD or fonts. Preserve health, build/perk readout and checkpoint loadouts. Gameplay legibility comes from room landmarks, visible attack poses and existing telegraphs.

```text
Typical encounter — top-down concept
       Existing gated exit / destination landmark
       +---------------------------------------+
       | stairs--raised side route--stairs     |
       |   pillar        guard        pillar   |
       | flank loop   open combat    flank     |
       | skirmisher  brute commitment lane     |
       |          readable entry view          |
       +---------------ENTRY-------------------+
             Existing checkpoint/loadout

Ceiling: complete overhead coverage, higher over combat/jump lanes.
HUD/loadout: unchanged; nothing added over combat telegraphs.
```
Editor-only diagnostics: existing patrol/vision gizmos plus selected contact markers, room bounds and validated spawn/exit anchors. Any layout visualization remains editor-only.

# Key Asset & Context
## Verified state and risks
- MainMenu is currently loaded; level findings are from saved scene serialization and prefab inspection, not runtime evidence or a visual walkthrough.
- Both gameplay scenes have one child-collected, layer-0, PhysicsColliders NavMeshSurface with existing baked data, type 0. No links, modifiers or modifier volumes were found. Three/four gate NavMeshObstacles are serialized in Level 01/02 respectively; ground agents are inherited from enemy prefabs, not zero in the resolved scenes.
- Existing type-0 bake settings: radius 0.5, height 2, step 0.75. Basic prefab: radius 0.4, height 2; brute: radius 0.65, height 2.8. Both have kinematic bodies. Flyers have no agent and use collision-aware flight. The brute's larger physical clearance must be addressed, not assumed from its current type-0 bake.
- Level 01 has three wired rooms, exit Z values 14/48/82; Level 02 has four at 18/60/102/144. Existing authored patrol groups are present. Preserve these progress boundaries.
- Existing camera uses a 5-unit orbit, 1.5-unit pivot offset and world-layer spherecast collision. Ceilings/arches must participate in camera collision without constantly forcing it into the player; validate full pitch range and airborne movement.
- Decrepit Dungeon LITE contains floor, wall, corner, arch, doorway, stairs, pillar, ceiling and prop prefabs. Sample wall/floor/ceiling footprint is approximately 5.8 units, not an assumed 1-unit grid; Wall_A is about 5.8 units tall. Measure pivots, rotations and seam overlap before laying out modules. Keep relative proportions; use project-owned adapters/transition pieces where existing progress boundaries do not align exactly.
- Sample dungeon materials use `Standard`, incompatible with the active URP appearance without conversion. Create project-owned URP material copies/wrappers, preserving textures/normal scales; do not mass-convert all vendor assets. Skeleton demo materials already use URP/Lit.
- Existing realtime lights: Level 01 one directional (0.35) and six warm points (12, range about 23.8); Level 02 one directional (0.35) and eight warm points (12, range about 30.6). Broad point-light ranges overlap; retain baseline then redistribute/tune room practicals rather than adding lights blindly. Existing flat environment is retained initially. New ceilings change direct light/shadow behavior; visual tests must precede claims of adequate lighting.
- No global lighting bake/APV/post-processing overhaul is required. Inspect actual lights/transforms and bake settings in both open levels before editing; keep the existing realtime workflow and limit shadow-casting practicals.
- Brute bridge currently overwrites legs/hips/arms in LateUpdate; controller rotates basic weapon sockets and rolls model roots on death. These procedural owners must be opt-out for animation-backed presentation, while retained for legacy flyers.
- `EnemyController` is sealed, so extend via opt-in profile/component composition, not new subclasses. Maintain `IDamageable`, `IsAlive`, `Health`, `Died`, `Engage(PlayerHealth, Bounds)`, `ResetEnemy(Vector3, Quaternion)`, `State` and timing contracts.
- AssetDatabase dependency/dependent queries verified both scenes consume existing enemy prefabs, shared controller/hitboxes and player systems. Script call sites require separate scans. Dedicated dependency tooling was unavailable in this session; use available dependency tooling or equivalent AssetDatabase queries before every edit/delete.
- Avoid loading scene assets through `LoadAllAssetsAtPath`: it produced inspection errors during discovery. Use scene serialization reads or safe scene inspection after approval. Those errors are not a diagnosed gameplay failure.
- Domain Reload remains disabled. Use compatible tests; request permission before changing editor reload settings and restore any temporary changes. Preserve the user's save bytes during testing.
- `DungeonUpgradeBuilder.cs` destructively rebuilds scenes/player/enemy prefabs. Do not run it. Guard/deprecate its outdated rebuild command or update it only to prevent resurrection/overwrite of obsolete content; do not silently rewrite it into a new full generator.

## Assets to modify
- `Assets/Scenes/Level_01.unity`, `Level_02.unity`: room geometry, ceilings/decoration, practical-light layout, patrols, replacement enemy instances, encounter arrays, navigation and safe anchor wiring. Preserve player overrides, Canvas, input/camera wiring and transition logic.
- `Assets/Scenes/Level_01_DungeonNavMesh.asset`, `Level_02_DungeonNavMesh.asset`: rebake for changed collision geometry, preserving references where possible.
- `Assets/Prefabs/Enemies/BruteEnemy.prefab`, `Assets/Models/Enemies/Brute/BruteAnimator.controller`, `Assets/Scripts/Enemies/BruteAnimatorBridge.cs`: imported animation graph, Animator-only presentation and tuned contact/timing.
- `Assets/Scripts/Enemies/EnemyController.cs`: opt-in profile-driven animated attack timeline, presentation ownership flags and safe lifecycle hooks; preserve legacy FSM/numeric/API contracts and flyer defaults.
- `Assets/Scripts/Enemies/BruteArmHitbox.cs`: bounded post-animation sweeps and contact/window reset if required.
- `Assets/Scripts/Systems/EncounterRoom.cs`: only if essential validation/reset wiring is needed; keep progression semantics and death counting.
- `Assets/Scripts/Systems/LevelSession.cs`: restore-time saved-pose occupancy/recovery integration, preserving loadout restoration ordering and progress inference.
- `Assets/Scripts/Editor/DungeonUpgradeBuilder.cs`: minimal safety guard/deprecation/documentation preventing obsolete rebuilds; never execute its regeneration.
- Existing enemy test files: update basic-prefab assumptions to the replacement roster; retain flyer and AI contract coverage.

## Assets to create
- `Assets/Prefabs/Environment/DecrepitDungeon/`: project-owned module wrappers for selected floors/walls/corners/ceilings/arches/doorways/stairs/pillars/props; collision and URP overrides local to these wrappers.
- `Assets/Materials/Dungeon/Decrepit/`: URP copies of used dungeon materials only.
- `Assets/Prefabs/Enemies/DungeonSkeletonBase.prefab`, `DungeonSkeletonSkirmisher.prefab`, `DungeonSkeletonGuard.prefab`: native demo visuals plus gameplay components/tuning variants.
- `Assets/Models/Enemies/DungeonSkeleton/DungeonSkeleton.controller`: native Generic graph with continuous attack presentation and explicit missing-role fallbacks.
- `Assets/Scripts/Enemies/DungeonSkeletonAnimatorBridge.cs`: native animation presentation without manual bone/socket overwrite.
- `Assets/Scripts/Enemies/EnemyAttackProfile.cs` and `Assets/Data/Enemies/Attacks/{BruteUnarmed,SkeletonSkirmisher,SkeletonGuard}.asset`: exact clip references, playback rate, windup/contact/recovery boundaries, reach, damage/step and facing commitment. Prefer a small shared contract over a second AI architecture.
- Project-owned clip copies under `Assets/Models/Enemies/{Brute,DungeonSkeleton}/Clips/` only when bake/root/event settings require local changes; otherwise reference exact vendor subclips without editing vendors.
- `Assets/Scripts/Systems/LevelSpawnSafety.cs`: capsule/ground/support validation plus authored progress-band safe anchors; no NavMesh-only snapping for the CharacterController player.
- `Assets/Tests/Editor/DungeonRevampTests.cs`, `Assets/Tests/PlayMode/DungeonRevampTests.cs` or equivalent files within verified existing test assemblies; no runtime-assembly restructuring.
- `Assets/Tests/DungeonRevamp/Verification.md`: dependency audit, actual tests/screenshots, material/animation limitations, room diagrams and deprecated-builder warning.

## Conditional / retired assets
- Brute-specific agent type and additional per-level NavMesh data/surfaces if clearance proof warrants it. Inspect/modify `ProjectSettings/NavMeshAreas.asset` through supported navigation settings tooling, never by guessing an ID. Match agent types; do not change the player/flyer setup.
- `BasicEnemy.prefab` and `SkeletonBasic.controller`: remove/archive after all dependents and code consumers are migrated. Shared `SkeletonAnimatorBridge.cs`, Polytope assets, player and flyer sources remain unless independently proven unused.
- No vendor rig/material/animation edits, new generated models/clips, extra packages, store/backend changes, destructible props or new runtime UI.

# Implementation Steps
1. **Baseline and impact audit.** Open each gameplay scene safely after approval; inventory hierarchy, resolved enemy counts, prefab overrides, gates/obstacles, routes, lighting, camera, saved-pose/progression anchors and tests. Repeat dependencies/dependents and call-site/string scans for changed assets. Back up scenes/save bytes through the approved execution workflow, record movement/weapon values and capture before views. Dependencies: none.
2. **Asset-fit and animation proofs.** In isolated test setups, test module pivots/seams/colliders and URP material copies; preview giant clips on the existing brute with procedural pose disabled; preview native demo skeleton clips/embedded equipment. Verify contact trajectories, root drift, rig compatibility and missing roles. Preserve brute model unless failed proof warrants the permitted GiantDummy fallback. Dependencies: Step 1.
3. **Graybox both levels within anchors.** Author the seven room concepts with explicit main/flank/elevation routes and updated patrol/spawn proposals. Validate camera, jump/dash ceilings, capsule clearances, reachable melee spaces, gate blocking and safe checkpoint lanes before decoration. Keep encounter and exit-Z bands unchanged. Dependencies: Steps 1–2.
4. **Shared animation-backed enemy attack path.** Add attack profile/component contract and controller opt-in flags; preserve legacy FSM and flyer path. Drive one continuous attack clip/timeline across windup/contact/recovery, stop procedural socket/root posing only for participating enemies, and synchronize late-frame damage sampling. Unit-test interruptions, phase boundaries and one-hit behavior before populating scenes. Dependencies: Step 2.
5. **Implement tactical brute.** Replace empty/procedural presentation with verified giant idle/walk/run/unarmed/stagger clips. Tune actual contact range, commitment, windup/recovery and arm sweeps; fit unchanged model/capsule/hand references. Validate clear telegraphs and no sliding/root drift. Document death fallback and any approved model fallback. Dependencies: Step 4.
6. **Build and migrate demo skeleton roster.** Create base and two tuned melee variants using native Generic clips and visible-contact markers. Replace all old basic instances, remap room arrays/patrols/reset positions and update test references. Ensure the two variants do not imply new meshes or unsupported block/ranged animations. Retire old basic assets only after zero-consumer audit; preserve player/flyer/vendor dependencies and guard the obsolete builder. Dependencies: Steps 2, 4.
7. **Environment art and ceiling pass.** Replace graybox surfaces with project-owned dungeon wrappers and URP material copies; add selected props/decals while keeping movement lanes and attack readability. Use complete overhead coverage with vaulted clearance above aerial/combat areas. Redistribute/tune existing practical lights after direct property/transform checks, avoiding excess shadow lights and preserving existing rendering settings. Dependencies: Steps 2–3, 5–6 for final encounter sightlines.
8. **Navigation and collision bake.** Bake both changed environments with existing matching surfaces and static collider geometry; exclude cosmetic ceiling tops/irrelevant decorations from walkable navigation where needed while keeping camera/player collision. Validate every ground spawn/patrol/combat route and gate open/closed behavior. Check brute radius 0.65/height 2.8 against physical geometry and bake clearance; add a matching brute-specific type/surface when type 0 cannot guarantee safe traversal. Avoid automatic jump links. Dependencies: Steps 3, 5–7.
9. **Saved-pose and encounter lifecycle safety.** On Continue, validate the restored player capsule against new walls/ceilings and support. Preserve valid grounded or legitimate airborne poses; repair invalid ones to a safe authored anchor in the same progress band, before `Respawned` causes room-clear inference. If no safe candidate exists, fail explicitly without destroying the save or silently awarding progress. Preserve loadouts/completed levels, no save schema migration by default. Verify start/checkpoint/goal and repeatable loadout occupancy after rewiring. Dependencies: Steps 1, 3, 6–8.
10. **Pacing, regression and acceptance.** Test all seven rooms, skeleton roles, brute contact/dodge/recovery, flyer flight, navigation, saves and camera under ceilings. Tune placements/timings before increasing population; ensure heavy weapons/aerial momentum remain viable. Run supported automated/manual tests and a Windows build smoke test if available. Record before/after views and distinguish passed, failed and unrun checks. Dependencies: Steps 5–9.

# Verification & Testing
- **Asset authenticity/rigs:** exact clip names/path IDs and intended loop modes; no preview or RM variants accidentally selected; giant clips human on valid brute Avatar, skeleton Generic clips on the matching native hierarchy. No unsupported retargeting claim. Verify vendor assets unchanged.
- **Continuous attack timeline:** full clip advances once from windup through recovery; no restart at phase boundaries, double attack window, damage outside contact, or abrupt frame skips at varied FPS. Stagger/death/disable/reset immediately close hitboxes and cancel buffered presentation.
- **Contact and fairness:** visible hands/blade align with actual collision, one damage registration per swing across multiple colliders/hands, wall/closed-gate/team checks, no hit through ceiling/floor from another height. Brute cannot track the player through a late-windup commitment or create an invisible unsupported slam AoE.
- **AI/variants:** retained Idle/Patrol/Alert/Attack behavior, finite occlusion memory/investigation, viable routes, different guard/skirmisher pacing, no compulsory new animations to satisfy unavailable roles; flyers unchanged except placement/clearance.
- **Retargeting/model:** brute textures/armor proportions/feet remain plausible, no hip origin snapping, no two movement owners, no root drift or procedural pose fighting. Document if GiantDummy fallback is used. Skeleton equipment must not double up or detach.
- **Level design:** each room has a distinct landmark and encounter problem, meaningful alternate approach, usable open combat area and clear exit orientation. Flanks stay inside encounter bounds; no bypass of gate/Z progression; seven rooms retain existing checkpoint/transition sequence.
- **Traversal/camera:** double jumps, bunny-hop momentum, all four aerial attacks, dash charge/cancel, stairs/ledges, full camera yaw/pitch and ceiling collision; no persistent camera push into player, floor seams, snagging tiny props, hidden pits or unavoidable ceiling collisions on required routes.
- **Navigation:** complete paths for ground spawns/routes/combat destinations, matching agent types, adequate brute radius/height clearance including doorways/stairs, correct gate carving, no decorative roof/cage-top navigation islands, no dangling links or infinite path-error spam. Flyers cannot clip ceiling/arches or become unreachable room-clear targets.
- **Replacement integrity:** no old basic gameplay instances, room arrays contain only valid unique enemies, correct initial counts and one death callback per kill, respawn restores each enemy once, all-enemies-dead opens each exit. No deletion of shared Polytope assets or reintroduction via outdated builder/tests.
- **Saves/progression:** real save protected; test v1/v2/loadout preservation, valid old poses, old poses now inside props/walls, airborne saves, checkpoints, missing safe candidate, deaths, F5, Continue and scene transitions. Recovery remains in the correct exit-Z band; no unearned cleared rooms or overwritten loadout/progress.
- **Rendering/lighting:** no pink Standard materials in new gameplay modules, normal/AO/texture tiling consistent, no excessive light overlap, readable characters/telegraphs under enclosed ceilings. No unrequested lighting-bake or global URP changes.
- **Performance:** compare identical paths/encounters before and after at 1080p; inspect draw calls, shadows, collision queries and bounded hit sweeps. Static module batching/instancing where supported; no per-frame scene scans or dynamic navigation rebuilds. Do not invent a performance target not agreed with the user.
- **Regression:** installed player movement, four builds/perks, shield fit/guard/bash, momentum damage, blood/dash effects, health recovery, loadout pause/input and main menu remain intact. Run existing AI/weapon tests using compatible test discovery.
- **Acceptance:** both levels visibly use the new walls/floors/ceilings/decoration with substantial spatial improvements; brute uses authentic giant motion and readable tactical timing, retaining current model if viable; demo-based skeleton variants replace the old basic enemy throughout gameplay. Explicitly report the demo-only roster, one giant attack and unavailable animation roles, plus automated versus manual/unrun verification.

