---
name: sprite-sheet-slicing
description: Guidelines for preparing, background-removing, and slicing 2D character sprite sheets in Unity without ground shadows, interior erasure, or pivot jitter.
---

# Sprite Sheet Slicing & Preparation

Use this skill whenever preparing or slicing a 2D character sprite sheet in *ADVENTURES OF INERTIA*.

## Rules

1. **Tint-Ready Interior vs. Pure-White Exterior:**
   - Keep character fills light-grey (`~#E6E6E6`) with dark charcoal outlines (`< 180` RGB) and pure `#FFFFFF` exterior background so background removers never erase interior fills.
   - Use an exterior flood-fill threshold (`RGB >= 205`) to strip faint ground drop-shadows before background removal.
2. **Never Use Fixed-Grid Slicing on Hand/AI-Drawn Sheets:**
   - Detect row bands and column islands via alpha projection (`a > 15`) with `2 px` padding.
3. **Eliminate Playback Jitter:**
   - Use **uniform row height** (`bandTop..bandBottom`) across every frame in an animation row so the ground plane never shifts.
   - Compute `pivot.x` from the **head/torso center** (top 38% of the sprite) rather than `0.5` of the full bounding box, so extended weapons or limbs never shift the character horizontally.
4. **Never Hand-Edit `.meta` Sprite Rects:**
   - Always slice through Unity's `ISpriteEditorDataProvider` (`BaseCharacterSpriteSlicer.cs` or `unity command script eval`).
