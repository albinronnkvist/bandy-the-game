# AGENTS.md

Guidance for AI coding agents working in this repository. Keep changes small, focused, and consistent with the conventions below.

## Project overview

Bandy The Game is a Godot 4 game written in C# targeting .NET 10. The project uses the `Godot.NET.Sdk` and follows standard Godot project layout.

- **Engine:** Godot 4.7 (`Godot.NET.Sdk/4.7.2`)
- **Language:** C# on `net10.0`
- **SDK pin:** `global.json` pins the .NET SDK to `10.0.404` (`rollForward: latestPatch`)
- **Root namespace:** `AlbinRonnkvist.BandyTheGame`

## Layout

- `Scripts/` — C# source (one class per file, PascalCase filenames matching the type)
- `Scenes/` — Godot `.tscn` scene files
- `Assets/` — art, audio, and other binary resources
- `docs/` — reference material (e.g. the FIB rule book)
- `project.godot` — Godot project settings; edit via the editor when possible

## Build and run

```bash
dotnet restore          # restore with lock file
dotnet build            # warnings are errors (see Directory.Build.props)
```

Running the game requires the Godot editor (headless CLI also works). Do not invent new CLI entry points — launching happens through Godot.

## Code style

Enforced via `Directory.Build.props` and `.editorconfig`; the build will fail on violations.

- `Nullable` is **enabled** — annotate reference types correctly; do not suppress with `!` unless unavoidable.
- `TreatWarningsAsErrors` and `AnalysisMode=All` are on — fix the warning, do not silence it.
- 4-space indentation, LF line endings, UTF-8, final newline required.
- `ImplicitUsings` is enabled — do not add redundant `using` directives for namespaces already pulled in implicitly.
- Suppressed analyzers (project-wide): `CA2000`, `CA2213` — Godot manages node lifetimes, so disposal rules do not fit. Don't re-enable without discussion.

## Conventions

- Keep scripts under `Scripts/`, scenes under `Scenes/`. Don't create parallel folder structures.
- Each `.cs` file ships with a matching `.cs.uid` managed by Godot — commit both; don't edit the `.uid` by hand.
- Prefer composing behavior on Godot nodes over building parallel class hierarchies.
- Don't add new top-level config files (CI, formatters, build props) without asking; the existing set is intentional.

## Tooling

- **Husky** pre-commit hooks run CSharpier on staged C# files. Don't skip hooks (`--no-verify`) unless explicitly told to.
- **MCP:** project-level MCP servers live in `.mcp.json` at the repo root (currently a Godot MCP server). Commit updates there rather than in IDE-specific config.
- **IDE:** `.idea/` holds Rider config. Agents should not depend on Rider being present — everything above works from the CLI.

## Commits and PRs

- Branches: `feature/<slug>`, `fix/<slug>`.
- Keep commits focused; commit messages describe the *why*.
- Do not push, open PRs, or merge without explicit instruction from the user.
