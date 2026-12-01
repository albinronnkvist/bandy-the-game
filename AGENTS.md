# AGENTS.md

Bandy The Game is a 3D ice bandy game for PC, inspired by FIFA and NHL, built with Godot .NET and C#.

- Build: `dotnet build`
- Import Godot: `godot --headless --editor --import`
- Run interactively (humans): `godot --path .`
- Run headless smoke (agents/CI): `godot --headless --path . --quit-after 120`

## Additional guidance

- [Game design](docs/GAME_DESIGN.md) — gameplay goals and bandy rules.
- [Godot conventions](docs/GODOT.md) — geometry, physics and resources.
- [Development](docs/DEVELOPMENT.md) — C# conventions, formatting and testing.

Preserve unrelated user changes. Ask before adding dependencies or changing architecture, SDKs or CI. Do not commit, push or merge without permission.
