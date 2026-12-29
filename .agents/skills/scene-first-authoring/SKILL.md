---
name: scene-first-authoring
description: Rule requiring GameObjects, components, colliders, and scene references to be authored directly in the Unity scene in Edit Mode by default rather than spawned at runtime.
---

# Scene-First Authoring (Edit Mode by Default)

1. **Edit Mode First:** By default, add GameObjects, components (e.g., `CircleCollider2D`, `BoxCollider2D`, `SpriteRenderer`, debug visualizers, enemy placeholders), and serialized references directly in the Unity scene in Edit Mode.
2. **Avoid Runtime Spawning by Default:** Do not auto-spawn or auto-add scene components at runtime in `Awake()`/`Start()` unless runtime spawning is explicitly requested for a dynamic mechanic (and only add minimal fallbacks if needed for isolated unit tests).
3. **Save & Dirty:** Always mark modified objects/scenes dirty and save the scene so changes are immediately visible and editable in the Unity Inspector.
