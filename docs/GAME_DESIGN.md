# Game design

## Vision

Create a 3D ice bandy game inspired by FIFA and NHL, balancing realistic sports simulation with responsive and enjoyable gameplay.

- Target Windows and Linux PC with Forward+ rendering and a 60 FPS performance goal.
- Prioritize offline single-player and a playable match before league, season or career modes.
- Aim for full 11 vs 11 matches and intelligent tactical team AI.
- Use a broadcast-style camera and controller-first controls (PlayStation and Xbox), with keyboard support.
- Prioritize gameplay over detailed graphics. Placeholder geometry is acceptable during prototyping.

## Gameplay

- Momentum-based skating with acceleration, turning, sprinting and braking.
- Physical ball movement, possession, dribbling, passing and shooting.
- Goalkeepers, teammate and opponent AI, and match rules.

Verify official rules, field markings and measurements against the FIB rulebook before implementing them. Use the reference material in `docs/` if available. Clearly distinguish regulation measurements from tunable gameplay values.

For implementation conventions, see [Godot conventions](GODOT.md).
