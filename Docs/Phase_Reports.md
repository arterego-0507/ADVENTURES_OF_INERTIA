# Phase Reports — INERTIA — THE COLOSSUS

## Phase 0 — Sprite Design Sign-Off
* **Artifacts:**
  * `Assets/Art/Sprites/BaseCharacter/BaseCharacter_LineGuidance.png` (12-Principles construction sheet: Idle 6f, Run 8f, Unarmed & Wooden Weapon)
  * `Assets/Art/Sprites/BaseCharacter/BaseCharacter_Idle_Run_Sheet.png` (neutral light-grey tint, pure `#FFFFFF` background, ground shadows removed)
  * `Assets/Art/Sprites/BaseCharacter/BaseCharacter_Idle_Run_Sheet-background-removed.png` (transparent PNG, interior transparent holes filled)
* **Visual Sign-Off:** Approved by user.

---

## Phase 1 — Base Setup (`1.base-concepts`)
* **Git & Tooling:** Initialized standalone `.git`, Unity `.gitignore`, `origin` remote (`arterego-0507/ADVENTURES_OF_INERTIA.git`), `Docs/RCA_Log.md`, and installed `gamedev-craft` skills + `sprite-sheet-slicing` skill in `.agents/skills/`.
* **Code & Sprites:**
  * `Assets/Scripts/Core/GameConstants.cs` (`PlayerMaxHits = 4`, `ColossusHeightScale = 3f`, `RoarWindowSeconds = 5f`, `TargetEncounterSeconds = 90f`)
  * `Assets/Scripts/Editor/BaseCharacterSpriteSlicer.cs` (alpha-projection bounding-box slicing, uniform row height, head-centered X pivots for 28 sprites)
  * `Assets/Tests/EditMode/BaseSetupSmokeTests.cs`
* **Tests:** EditMode `1/1 Passed`.

---

## Phase 2 — Player Definition, Base Movement SM & Ground Jump Recoil (`2.player-movement`)
* **Architecture & Code:**
  * `Assets/Scripts/Game.Runtime.asmdef` & `Assets/Scripts/Editor/Game.Editor.asmdef`
  * `Assets/Scripts/Core/IState.cs`, `StateMachine.cs`, `CharacterMotorBase.cs`
  * `Assets/Scripts/Arena/ArenaTile.cs` (step-on weight dip + jump reaction bounce + Phase 6 wave offset hook)
  * `Assets/Scripts/Arena/ArenaController.cs` (coordinates scene-placed `topTiles`)
  * `Assets/Scripts/Player/PlayerMovementStates.cs` (`Idle`, `Run`, `Jump`, `Fall`, `Land`)
  * `Assets/Scripts/Player/PlayerController.cs` (apex-derived gravity, coyote time `0.1s`, jump buffer `0.13s`, early-release cut `0.45x`, keyboard + gamepad input, step/jump floor coupling)
  * `Assets/Scenes/SampleScene.unity` (Edit-Mode placed `Arena` with 20 base tiles + 20 responsive top rectangular tiles with `BoxCollider2D` + walls + green-tinted `Inertia`)
* **Tests (Live Unity Editor):**
  * EditMode: **3/3 Passed** (`BaseSetupSmokeTests`, `StateMachineTests` ×2)
  * PlayMode: **2/2 Passed** (`PlayerMovementTests.HorizontalInput_MovesPlayerAndFlipsFacing`, `PlayerMovementTests.StepAndJump_DipsTileOnStepAndBouncesOnJump`)
* **RCA Logged:** `Docs/RCA_Log.md` — PlayMode ground-check self-collider overlap fixed via `ContactFilter2D` excluding self (`Repeat Count: 1`).

---

## Phase 3 (`3.locomotion-ground`) — Step 1: Weaponized Locomotion & Physics Polish
* **Code & Architecture:**
  * `Assets/Scripts/Core/SpriteFrameAnimator.cs` & `IKnockbackReceiver.cs`
  * `Assets/Scripts/Player/PlayerMovementStates.cs` (`Idle`, `Walk`, `Run`, `Jump`, `Fall`, `Land` via shared `PlayerGroundedMoveState`)
  * `Assets/Scripts/Player/PlayerController.cs` (`Rb.gravityScale` active + `bounceScale` jump impulse, Option A `AddForce` horizontal movement, `RT`/`Shift` Sprint, wall-ground exclusion, coyote `Fall` stability)
  * `Assets/Scripts/Arena/ArenaTile.cs` & `ArenaController.cs` (two-tile straddle dip, asymmetric two-tile mid-air launch, speed-gated wall bounce-back force)
  * `Assets/InputSystem_Actions.inputactions` (Gamepad `Sprint` bound to `<Gamepad>/rightTrigger`)
  * `Assets/Scenes/SampleScene.unity` (wired `SpriteFrameAnimator`, `Idle_Weapon`/`Run_Weapon` frames, `LeftWallBounce` & `RightWallBounce`, `0.99` tile widths, `y = 13` walls)
* **Skills Created:** `.agents/skills/ask-before-mechanic-choice/SKILL.md`, `.agents/skills/grounded-seam-stability/SKILL.md`
* **Tests (Live Unity Editor):**
  * EditMode: **3/3 Passed**
  * PlayMode: **7/7 Passed** (`HorizontalInput_MovesPlayerAndFlipsFacing`, `StepAndJump_DipsTileOnStepAndBouncesOnJump`, `StraddledJump_LiftsForwardTileHigherThanBehindTile`, `StraddleTwoTiles_DipsBothTilesSmoothly`, `WalkAcrossMultipleDippingTiles_DoesNotGetStuckOnTileSeams`, `WallBounceTile_RecoilsIntoWallOnImpact`, `WallJump_DoesNotAllowInfiniteClimbOutOfArena`)
  * Manual Test Cases: **3/3 Passed** (Straddled asymmetric jump lift, Sprint wall bounce-back, Walk wall stop).

## Phase 3 (`3.locomotion-ground`) — Steps 2–4: Jump/Land/WallBounce Sprites & Ground 3-Slash Combo
* **Sprites Sliced (`BaseCharacterSpriteSlicer.cs`):**
  * `BaseCharacter_jump_dash_Dodge_wall_bounce_background_removed.png` → `Jump_Weapon_0..3`, `Land_Weapon_0..2`, `WallBounce_Weapon_0..2`, `Dash_Slide_Weapon_0..3`, `Dodge_Backflip_Weapon_0..4`
  * `Base_Character_Attack_combo_background_removed.png` → `Combo1_Slash_0..4`, `Combo2_Slash_0..4`, `Combo3_Smash_0..5`
* **Code & Architecture:**
  * `Assets/Scripts/Core/IHitboxReceiver.cs` & `Assets/Scripts/Player/PlayerHitbox.cs` (active-frame trigger hitbox, single-hit-per-swing guard)
  * `Assets/Scripts/Player/PlayerGroundComboState.cs` (buffered 3-slash combo, forward step impulse, run momentum preserved)
  * `Assets/Scripts/Player/PlayerMovementStates.cs` & `PlayerController.cs` (Jump/Fall/Land/WallBounce Frame 1 & Frame 3 + turn-around, `Player/Attack` binding)
  * `Assets/Scenes/SampleScene.unity` (wired `PlayerHitbox` and all new sprite arrays on `Inertia`)
* **Tests (Live Unity Editor):**
  * EditMode: **4/4 Passed** (`BaseSetupSmokeTests`, `PlayerComboTests`, `StateMachineTests` ×2)
  * PlayMode: **9/9 Passed** (`PlayerComboPlayModeTests` ×2, `PlayerMovementTests` ×7)
