# Root Cause Analysis (RCA) Log

> **Rule:** Whenever any test or validation gate fails, document the Root Cause Analysis (RCA) here. If the same root cause repeats **3 times**, extract it into a dedicated `.agents/skills/` skill to prevent recurrence.

| Date | Phase | Test / Gate | Failure Summary | Root Cause (RCA) | Fix Applied | Repeat Count |
|---|---|---|---|---|---|---|
| 2026-12-28 | Phase 2 | `PlayerMovementTests` (PlayMode) | Both PlayMode tests failed (`Expected: Run, But was: Land`; `Expected: Jump, But was: Fall`). | Single-hit `Physics2D.OverlapBox` returned the player's own `BoxCollider2D` because `groundCheckOffset.y + groundCheckSize.y * 0.5f > 0` (`+0.01`), causing `hit.gameObject != gameObject` to evaluate false. | Switched to `Physics2D.OverlapBox(..., ContactFilter2D, _groundHits)` scanning all hits excluding self, and shifted `groundCheckOffset.y` to `-0.08f`. | 1 |
