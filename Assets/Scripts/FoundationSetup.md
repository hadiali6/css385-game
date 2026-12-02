# Action-platformer foundation

> The project has now been upgraded to sword combat and room-based dungeons. See `Assets/Scripts/DungeonSetup.md` for current player/enemy wiring, air-dash controls, encounter layouts and NavMesh setup. The original traversal descriptions below are retained as foundation reference, not the current Level_01/Level_02 layouts.

## Start playing

Open `Assets/Scenes/MainMenu.unity` and press Play. The three new scenes are enabled in Build Profiles in this order: MainMenu, Level_01, Level_02. SampleScene was preserved and remains listed afterward. No enemies were created.

This project uses Unity 6000.6.9f1, URP 17.6.0, Input System 1.20.1 and uGUI 2.6.0. Gameplay scripts are renderer-independent. The editor scene builder chooses URP Lit or Standard based on the active pipeline; the supplied scenes/materials are configured for this project's URP. Switching render pipelines would require updating materials and pipeline-specific camera components.

## Scripts

- `Systems/GameData.cs`: versioned JSON data with completedLevels, lastActiveScene, playerPosition, playerRotation.
- `Systems/SaveSystem.cs`: JSON validation, temporary-file replacement, load/reset and progress-preserving pose writes.
- `Systems/LevelSession.cs`: scene entry, Continue restoration, local checkpoint, manual save, respawn and transitions.
- `Systems/Checkpoint.cs`: one-shot checkpoint trigger; updates the safe checkpoint pose.
- `Systems/KillPlane.cs`: respawns without deleting progress.
- `Systems/GoalZone.cs`: completes current scene and transitions once.
- `Player/PlayerInputReader.cs`: event-driven actions created in code; no PlayerInput component or generated input wrapper required.
- `Player/PlayerController.cs`: CharacterController movement, gravity, double jump, coyote time, jump buffer, air acceleration and momentum hops.
- `Player/ThirdPersonCamera.cs`: smooth orbit, immediate inward collision correction and eased outward recovery.
- `Player/PlayerCombat.cs`: three swings with configurable windup/active/recovery, input buffer, combo cooldown, additive lunges and active-frame overlap sphere.
- `Player/IMeleeDamageable.cs`: future damage receiver contract; no enemy implementation is included.
- `UI/MainMenuUI.cs`: runtime button callbacks, save-aware Continue and completion labels.
- `UI/PlayerSpeedReadout.cs`: horizontal speed and combo HUD.
- `Editor/FoundationSceneBuilder.cs`: construction utility used to assemble the scenes. Build accepts creation/deletion callbacks and refuses to overwrite existing scene files. The supplied scenes are already built; ordinary level editing does not need this utility.

## Input bindings

| Action | Binding |
|---|---|
| Move | WASD (normalized 2D composite) |
| Orbit | Mouse delta |
| Jump / double jump | Space (press separately twice) |
| Light attack | Left mouse button (press for each swing) |
| Manual save | F5 |
| Save and return to menu | Tab |
| Release cursor | Escape |
| Recapture cursor | Left click; this click does not attack |

The cursor locks on level entry and unlocks on menu entry or focus loss. Move, look, jump and attack require cursor capture; momentum/gravity continue when the cursor is released. Escape is not a pause menu. F5/Tab remain available when unlocked.

The existing `Assets/InputSystem_Actions.inputactions` was not modified. Gameplay uses its own runtime map. The menu EventSystem uses InputSystemUIInputModule with default UI actions.

## Movement tuning

Select Player in either level. Defaults:

- Walk speed: 8 m/s; ground acceleration: 45; ground braking: 30.
- Gravity: -28 m/s²; jump height: 2.2 m for each jump; terminal speed: -50 m/s.
- Air acceleration: 18; air wish speed: 8 m/s (limits acceleration along input direction, not total horizontal momentum).
- Jump buffer: 0.15 s; coyote time: 0.10 s.
- Landing grace: 0.12 s; successful momentum hop multiplier: 1.06; horizontal cap: 20 m/s.

Ground friction is delayed for the landing grace window. Jumping during that window retains and boosts momentum when speed exceeds half the walk speed. Outside that window, ground movement approaches walking speed gradually rather than instantly clamping. Air strafing adds velocity only while its projection along the wish direction is below the air wish speed. Landing resets the jump count; a third airborne press cannot add another jump.

When descending close to a surface, a jump press is held for landing rather than consuming the air jump. The proximity prediction uses vertical speed and the jump-buffer duration. Tune the buffer downward if that behavior feels too generous.

Watch the horizontal-speed HUD. Select Player to see the cyan velocity gizmo. For sustained hopping, press Space on each landing; simply holding Space does not automatically repeat jumps.

## Combat tuning

PlayerCombat exposes exactly three Swing entries. Values are seconds except damage and lunge (horizontal velocity impulse):

| Hit | Windup | Active | Recovery | Damage | Lunge |
|---|---:|---:|---:|---:|---:|
| 1 | .12 | .12 | .20 | 10 | 2 |
| 2 | .10 | .14 | .22 | 12 | 2.5 |
| 3 | .18 | .18 | .35 | 18 | 3 |

Attack buffer: .40 s; idle combo-chain window: .45 s; cooldown after hit 3: .30 s. Inputs never interrupt a current swing. Press near recovery to chain the next swing. Lunges add to existing momentum and respect the motor's speed cap. The gold slash cube sweeps during active frames only. Its collider is removed.

The hit sphere is centered at local (0,1,1.2), radius .85. A receiver implementing IMeleeDamageable is hit at most once per swing, even with multiple colliders. Receiver colliders must be non-trigger colliders included in Hit Mask. Damage is not applied to the player hierarchy. Restrict Hit Mask to a future damageable layer when targets are added.

## Level layouts

### Level_01

Starting flat runway, two offset gap landings, checkpoint, shallow 12-degree ramp, elevated speed runway, final double-jump gap and goal. A side wall near the start provides a camera-collision test. Green strips mark checkpoints; gold posts mark the finish.

### Level_02

Ascending separated platforms with 1.5 m rises, offset landings, a corner obstruction, rightward traversal, another turn, elevated runway and summit. Checkpoints break the route into shorter traversal sections. These are initial whitebox dimensions, not a difficulty-balanced final course.

## Scene setup / extending a level

1. Keep platform colliders solid and on Default layer. Player and its visuals use the built-in Ignore Raycast layer (2). Ground Mask and Camera Collision Mask include Default only, excluding player and trigger volumes. No new layers or Project Settings changes are required.
2. Player root scale is (1,1,1). CharacterController: height 2, radius .4, center (0,1,0), skin width .04, step offset .3, slope limit 55. The root position represents the feet. The visual capsule is a child at local y=1 with no separate collider. Do not add a dynamic Rigidbody to this root.
3. Player root has PlayerInputReader, PlayerController and PlayerCombat. Assign Main Camera's Transform to PlayerController Camera. Assign the collider-free slash child to PlayerCombat Slash.
4. Main Camera has Camera, AudioListener, ThirdPersonCamera and this project's URP camera data. Orbit Target points to Player root, Input points to PlayerInputReader. Near clip is .08. A sphere-cast radius of .25 covers the near-plane region; test again if you raise FOV or near clip substantially. Keep the target pivot out of solid geometry.
5. LevelSession has explicit references to PlayerController, PlayerInputReader, PlayerCombat, ThirdPersonCamera and StartSpawn. Place StartSpawn's feet approximately .08 m above a solid platform and rotate it toward the route.
6. A checkpoint has BoxCollider (Is Trigger), kinematic Rigidbody (Use Gravity off), Checkpoint, and a separate safe CheckpointSpawn Transform. Assign its LevelSession and Respawn Point. Trigger size defaults to (5,3,2); its center sits approximately 1 m above the platform. Place the respawn pose on solid ground, outside any goal trigger. Moving the marker alone does not update this pose or trigger.
7. KillPlane is a wide BoxCollider trigger below the route, with a kinematic Rigidbody and KillPlane referencing the session. Current size (180,3,180), center (10,-12,30). Expand it if the level expands. LevelSession also respawns below y=-20 as a fallback.
8. GoalZone has a BoxCollider trigger, kinematic Rigidbody and GoalZone. Assign session; set Next Scene to Level_02 for Level_01 or MainMenu for Level_02. Keep the safe checkpoint outside the goal.
9. Each Canvas is Screen Space Overlay with CanvasScaler (1920x1080, Match .5) and GraphicRaycaster. Keep one EventSystem with InputSystemUIInputModule per scene. MainMenuUI references all four Buttons and the two level labels. Gameplay HUD references PlayerController, PlayerCombat and its TMP label.
10. Save the scene and enable its exact name in Build Profiles before using scene transitions. Scene names are the save identifiers; renaming a scene requires updating references and invalidates that scene name in existing saves.

## Save semantics

File: `Path.Combine(Application.persistentDataPath, "action-platformer-save.json")`.

A checkpoint saves its explicit safe pose, not the trigger-entry position. F5 saves the player's exact current transform. Tab saves the current pose and returns to MainMenu. Continue loads lastActiveScene and applies the saved position/rotation before writing anything. CharacterController is temporarily disabled for teleportation; velocity, jump buffer and combat state reset.

Local respawning uses the last checkpoint (or spawn). F5 does not replace the in-session checkpoint. Continue uses the restored pose as the initial checkpoint for that session. Opening a level directly in the editor also restores a matching save; use Reset Save Data or select Level 1/2 from MainMenu to start that level fresh.

Level selection starts at the selected level's spawn while retaining completedLevels. Completing Level_01 saves its completion first, loads Level_02, then autosaves Level_02's spawn. Completing Level_02 returns to MainMenu while retaining its safe checkpoint pose, not the goal-trigger position. This prevents Continue from repeatedly triggering a goal. Menu entry itself is never saved as lastActiveScene.

Continue is disabled for missing/invalid JSON or unavailable scenes. Save write/read exceptions are logged rather than crashing the game. Writes replace via a temporary file, preserving the old file if writing fails. Reset deletes only this game's save and temporary file, not other files under persistentDataPath. This is a local development save system, not encrypted or authoritative anti-cheat storage.

## Verification and manual playtest

Verified: all C# scripts compile; JSON roundtrip preserves position/rotation; completedLevels survives subsequent scene saves; Reset removes the file; each new scene has zero missing scripts and exactly one EventSystem; foundation Inspector references and collider sizes are assigned. Existing save bytes were restored after persistence tests.

Automated Play Mode testing could not run because the project's Enter Play Mode options disable domain reload. Those settings were left unchanged. Movement feel, physics, combo timing, trigger transitions and rendered runtime UI still require a Play Mode pass. To permit automated verification, enable Reload Domain in Enter Play Mode settings. Runtime screenshots were not produced; any editor preview is not proof of runtime correctness.

Manual checks:
- From MainMenu, reset save: Continue should disable. Select Level 1.
- WASD should move relative to the orbit camera; move beside the start wall and orbit toward it to test collision avoidance.
- Jump twice, then press a third time: only two impulses. Land to reset.
- Build speed on the runway; buffer Space before landing and compare HUD speed before/after a hop. Confirm the 20 m/s cap.
- Press LMB near recovery three times: gold sweeps and HUD combo 1/2/3; wait past chain window to reset.
- Reach a green strip, fall, and confirm checkpoint respawn. Test F5 plus Tab plus Continue for pose/rotation restoration.
- Reach Level 1's gold posts: Level 2 should load. Complete Level 2: MainMenu should display both completion badges.
- Reset Save Data and verify the badges disappear and Continue disables.
