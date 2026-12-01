# Godot conventions

- One Godot unit represents one metre. X is field length, Y is height and Z is field width.
- Keep the existing runtime-generated field geometry approach unless a change is agreed.
- Use `_PhysicsProcess` and elapsed time for physics-based movement.
- Expose gameplay tuning parameters using `[Export]` where useful.
- Separate simulation, input and rendering where practical.
- Reuse materials and meshes where practical.
- Respect Godot node and resource ownership; do not dispose resources still in use or assume every disposable is managed by the engine.
- Commit generated `.uid` files with their scripts; do not edit UIDs manually.
- Do not commit the generated `.godot/` cache.

Consult [game design](GAME_DESIGN.md) for rule-related changes and [development guidance](DEVELOPMENT.md) for verification.
