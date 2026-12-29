---
name: grounded-seam-stability
description: Prevents false Fall/Land stutters and tile-seam snagging on multi-tile 2D floors in Unity.
---

# Grounded Seam Stability (2D Multi-Tile Floors)

Extracted after 3 RCA occurrences in Phase 2–3 (`Docs/RCA_Log.md`).

1. **Filter Self-Colliders:** Never use single-hit `Physics2D.OverlapBox` for ground checks; use `ContactFilter2D` + `Collider2D[]` buffer excluding self (`gameObject`).
2. **Smooth Seam Traversal:** Keep `stepDipOffset <= 0.025f`, use rounded `BoxCollider2D.edgeRadius` (`>= 0.12f`, shrinking `size` by `2 * edgeRadius`), and apply zero-friction `PhysicsMaterial2D` on both player and tiles.
3. **Prevent 1-Frame `Fall` Flicker:** Allow a small upward velocity tolerance (`linearVelocity.y <= 0.5f`) when grounded, and gate `Idle`/`Walk`/`Run` → `Fall` on `!IsGrounded && !HasCoyoteTime`.
