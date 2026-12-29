---
name: ask-before-mechanic-choice
description: Rule requiring the agent to ask the user before choosing between multiple valid implementation approaches for player movement or gameplay mechanics, including recommendations and rationale.
---

# Ask Before Choosing Mechanic Implementation

Whenever implementing player movement or any gameplay mechanic that can be done in multiple ways (e.g., `AddForce` vs. direct `linearVelocity`, kinematic curve vs. `Rigidbody2D` physics, animation-driven vs. timer-driven):

1. **Do NOT pick one silently.**
2. Present the viable options concisely with trade-offs.
3. **Include a clear recommendation and explain *why*** you recommend it.
4. Wait for the user to choose before writing code.
