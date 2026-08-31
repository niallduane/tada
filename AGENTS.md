# AGENTS.md

## What this repo is

Tada is a .NET global tool (`tada`) that scaffolds clean-architecture .NET Web API solutions. It ships as two NuGet packages built from `tada.slnx`:

- `src/Tada.Cli` - the `tada` command (`PackAsTool`, System.CommandLine). Contains no generated code itself; it orchestrates `dotnet` CLI calls.
- `src/Tada.TemplatePack` - a `PackageType=Template` pack. Compilation is disabled (`<Compile Remove="**\*" />`); every file under `templates/` is package content. The `.cs` files there are template text, not code that builds in this repo.

There are no test projects here. CI runs `dotnet test`, but it matches nothing.

## Commands

Recipes live in `justfile`; run `just` from the repo root (`set-local-source` uses the invocation directory).

| Task | Command |
| ---- | ------- |
| Build | `just build` (or `dotnet build`) |
| Pack both packages into `./output` | `just pack` |
| Full local dev loop | `just publish-locally` |
| Install/uninstall the tool + templates globally | `just install` / `just uninstall` |
| Regenerate the example solutions end to end | `just build-examples` |
| Reset examples and clean | `just clean` |

`just publish-locally` is the only way to test a change: uninstall the global tool, register `./output` as the `tada_project` NuGet source, pack, reinstall. The CLI itself runs `dotnet new install Tada.TemplatePack` before most commands, so template edits need a `pack` to be picked up.

`just clean` deletes every file under `examples/example1..3` except the driver `.sh` scripts. Do not put anything you want to keep there.

## How code generation works

Three mechanisms, usually combined in a single command:

1. **Embedded shell scripts** - `src/Tada.Cli/Scripts/*.ps1`, embedded resources read via `Assembly.GetResourceText`, with `$SOLUTION_NAME` / `$INFRA_NAME` substituted by plain string replace. `ProcessShell.Execute(script)` **strips all newlines** and runs the result as one line (`powershell.exe -Command` on Windows, `/bin/bash -c` elsewhere). So: every statement must end with `;`, no `#` comments, and nothing PowerShell-specific - these files are `.ps1` in name only and run under bash on macOS/Linux.
2. **`dotnet new` templates** from the template pack, invoked by short name.
3. **Injection tokens** - `FileUpdater.UpdateContent` does literal string replacement against marker comments already present in the generated solution:
   - `// <!-- tada injection token -->` in `Services/DependencyRegistration.cs`, `Database.Repositories/DependencyRegistration.cs`, `DatabaseContext.cs`, `InMemoryDatabaseContext.cs`
   - `// <!-- tada infrastructure injection token -->` in `Presentation.Api/Startup/DependencyRegistration.cs`

   The commands re-insert the token above their addition so it survives repeated runs. Anchor strings must match the template text exactly; changing a template line that a command replaces (for example `builder.Services.AddControllers();` in `NewSolutionCommand`) silently no-ops - `FileUpdater` never fails, it just writes the file back unchanged.

Most commands finish with `shell.DotnetFormat()` (`dotnet format`), so generated output does not need hand-formatting.

### Template short names

| Short name | Path under `templates/` |
| ---------- | ----------------------- |
| `tada-sln` | `solution/base` |
| `tada-sln-github` | `solution/github` |
| `tada-domain-service` | `domain/service` |
| `tada-service-basic` | `service/basic` |
| `tada-service-controller` | `service/controller` |
| `tada-database-entity` / `-repository` | `infrastructure/database/entity`, `/repository` |
| `tada-database-sqlserver` / `-mysql` / `-postgres` | `infrastructure/database/<Db>` |
| `tada-infra` | `infrastructure/base` |
| `tada-events-base` | `infrastructure/events/base` |

### Template placeholder conventions

- `TadaSourceName` - the solution namespace. It is `sourceName` in solution/database templates; in item templates it is the `nameSpace` symbol with `replaces` and `fileRename`.
- `TadaTemplateName` - the feature name; `sourceName` in item templates. Folders are pluralised in the template itself (`TadaTemplateNames/`), so a feature is always `<Name>` / `<Name>s`.
- `TadaIdType`, `TadaIdNameSpace`, `TadaIdTypeValue` - entity id type, its namespace, and its default literal (`""` for `string`, otherwise `default`). Fed from `.tada` -> `Templates.Entity`.
- `RenameToDot*` files and folders become `.*` via the generated `renameFile` symbol (`RenameToDottada` -> `.tada`, `RenameToDotagents` -> `.agents`). Never commit a literal dot-prefixed file into a template.
- Optional pieces are excluded with `sources.modifiers` conditions (`use_validators`, `use_repository`) rather than by branching in the CLI.

### The `.tada` file

Every generated solution has a `.tada` JSON file at its root (namespace, database type/name/container/credentials, packaging target, entity id type). `ConfigurationLoader` reads it from the **current working directory** and throws if absent, so all `tada add` / `tada db` / `tada app` commands must be run from a solution root. `NewSolutionCommand` writes the database section back after scaffolding.

## Generated solution architecture

Anything under `templates/solution/base` becomes a user's repo, so its conventions are the real product. `templates/solution/base/AGENTS.md` is the full spec, shipped into every generated solution - **read it before changing templates, and update it when conventions change.** In short: four layers under `src/`, numbered `1.Domain`, `2.Infrastructure`, `3.Services`, `4.Presentation`, with dependencies pointing inwards only; controllers talk to `Domain.Services` interfaces, services talk to repositories, entities never leave `2.Infrastructure`. `templates/solution/base/.agents/skills/` (as `RenameToDotagents`) ships agent skills alongside it.

## Repo conventions and gotchas

- Targets `net10.0`, pinned by `global.json` to SDK 10.0.102 with `rollForward: feature`. `TreatWarningsAsErrors` is on for both projects.
- The solution file is `tada.slnx`, not `.sln`. `CentralPackageManagerService` (run at the end of `tada new`) only accepts `.slnx`.
- Central package management with lock files: add versions to `Directory.Packages.props`, reference without a version, and restore so `packages.lock.json` updates and gets committed (`RestorePackagesWithLockFile` is on).
- `.editorconfig` sets LF and `insert_final_newline = false`.
- PRs must carry one of the release-drafter labels (`major`, `breaking`, `minor`, `enhancement`, `feature`, `patch`, `bug`, `fix`, `maintenance`) or `pr-label-check` fails.
- The published package version comes from the release tag (`VERSION=${TAG#v}`); the `PackageVersion` in the csproj files is only a local default.

## Adding a capability

A new generator is usually: a template directory with `.template.config/template.json` (unique `identity` and `shortName`), plus a `Command` subclass under `src/Tada.Cli/Commands/` registered in `Program.cs` or its parent command, that calls `dotnet new <shortName>` and then patches registration via an injection token. Verify with `just publish-locally` followed by a run in a throwaway directory or `examples/`.
