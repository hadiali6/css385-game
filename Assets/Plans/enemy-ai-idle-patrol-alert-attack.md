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