# Development

## C# and tooling

Use the repository's project files and `global.json` as the source of truth for Godot and .NET versions. Follow `.editorconfig`, CSharpier and existing compiler settings.

- Use file-scoped namespaces matching the directory structure.
- Add meaningful XML documentation to classes and members; use `<inheritdoc />` where appropriate.
- Use named constants for domain measurements and tuning defaults.
- Keep code independent of Rider. Respect existing Godot-specific analyzer suppressions; do not introduce new ones without agreement.

## Commands

From the repository root, as applicable:

```bash
dotnet tool restore
dotnet restore
dotnet build
dotnet csharpier check .
```

Use `dotnet csharpier format <path>` to format changed supported files. Run `dotnet test` once test projects exist. For engine changes, import with `godot --headless --editor --import` when needed and use a bounded smoke run such as `godot --headless --path . --quit-after 120` after building.

## Testing

- Use xUnit for engine-independent rules, calculations and simulation logic when tests are introduced.
- Add regression tests for bugs.
- Prefer deterministic random seeds where randomness is involved.
- Run relevant builds, formatting checks and tests. Report any checks not performed or failures that remain.
- Gameplay feel and visual quality require manual playtesting.

## Git

Use `feature/<slug>` or `fix/<slug>` for branches when needed. Do not bypass Husky hooks or weaken tests to make checks pass. Ask before opening pull requests.
