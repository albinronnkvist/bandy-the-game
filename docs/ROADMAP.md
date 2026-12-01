# Roadmap

Implementation plan for Bandy The Game. One step at a time, smallest useful increment.
Mark steps `[x]` when merged. Keep this file honest — delete steps that turn out wrong.

See [Game design](GAME_DESIGN.md) for the overall vision.

## Status legend

- `[ ]` not started
- `[~]` in progress on the current branch
- `[x]` landed

## M0 — Foundations

- [x] Full-size field with markings, goals and collisions.
- [x] Player capsule with WASD/left-stick translation.

## M1 — Player feel

Make the skater feel alive before anything else moves.

- [x] **1.1** Face direction of travel. Smoothly rotate the body around Y toward the current velocity; freeze facing when nearly stationary.
- [x] **1.2** Sprint input (`move_sprint`, default Shift / right trigger) raising max speed while held; add a stamina cap later.
- [x] **1.3** Hard brake input (`move_brake`, default Space / left trigger) using a higher deceleration than coast.
- [x] **1.4** Broadcast-style follow camera: anchor behind and above the player, smoothed position and look-at.

## M2 — The ball

- [x] **2.1** Ball `RigidBody3D` with FIB-rough mass, radius and friction; spawn at centre spot.
- [x] **2.2** Possession trigger on the stick-end: if the player is close and facing the ball, carry it with a lead offset.
- [x] **2.3** Dribbling: carried ball drifts around the stick-end, with small random noise and speed-scaled lead distance.

## M3 — Actions

- [x] **3.1** Pass (face button): release the ball with a speed derived from stick tilt or charge time; aim down current facing.
- [x] **3.2** Shot (other face button): higher impulse, flatter trajectory; charge meter.
- [ ] **3.3** Aim assist / nudge toward intent (teammate direction, open net).

## M4 — Goals and score

- [x] **4.1** Goal trigger volumes inside each net; detect the ball crossing the goal line.
- [x] **4.2** Score state and a minimal HUD showing both scores and a running clock.
- [x] **4.3** Face-off: reset ball to the centre spot after a goal; brief ready phase.

## M5 — Goalkeeper

- [x] **5.1** Goalie node tracks ball lateral position inside the crease, with clamped speed.
- [x] **5.2** Save on contact — ball bounces off the goalie's hitbox.
- [x] **5.3** Simple catch-and-release, one puck at a time.

## M6 — Opponent and teammate skeletons

- [x] **6.1** One opponent skater that chases the ball carrier with a crude pursuit curve.
- [x] **6.2** One teammate that holds open space toward goal.
- [x] **6.3** Possession change on physical contact + ball proximity.

## M7 — Match flow

- [x] **7.1** Match clock (two halves, configurable minutes).
- [x] **7.2** Out-of-bounds detection and face-off at closest legal spot.
- [x] **7.3** Free stroke on foul (hitbox overlap while opponent holds the ball).
- [x] **7.4** End-of-half / end-of-match states.

## M8 — Scale to 11v11

- [x] **8.1** Team container that spawns N skaters at starting positions.
- [x] **8.2** Role tags (back/mid/forward) with per-role positioning anchors.
- [x] **8.3** Simple formation shape that follows the ball's longitudinal position.

## M9 — Polish

- [x] **9.1** Main menu, pause menu, settings.
- [x] **9.2** Controller rebinding UI. _(Keyboard rebinding only; gamepad buttons stay as declared in project.godot.)_
- [x] **9.3** Placeholder commentary / crowd SFX. _(Wiring + log cues; drop audio assets into res://Assets/audio/ and assign streams on the MatchAudio players.)_
- [ ] **9.4** First pass at skater and ice visual fidelity.

## Out of scope for now

Leagues, seasons, career, online multiplayer, authentic physics beyond "plays well."
