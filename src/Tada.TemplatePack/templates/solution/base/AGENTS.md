# TadaSourceName

A .NET 10 Web API built on clean/onion architecture and scaffolded by the
[Tada](https://github.com/niallduane/tada) CLI. Most new code is generated rather than
hand-written, so read this before creating files.

## Commands

This repo uses `just`. Run `just --list` before proposing any command; prefer recipes over raw
`dotnet` or `docker` invocations.

| Task | Command |
| ---- | ------- |
| Build | `just build` |
| Run tests | `just test` |
| Run the API with hot reload | `just run` |
| Start/stop dependencies | `just docker-up` / `just docker-down` |
| Add a migration | `just add-migration <Name>` |
| Apply migrations | `just update-database` |

The API port is assigned per solution. Read
`src/4.Presentation/TadaSourceName.Presentation.Api/Properties/launchSettings.json` for the URL
rather than assuming one. The Scalar API reference is served at `/scalar`, and the OpenAPI
documents at `/openapi/{version}.json`.

## Scaffolding with the Tada CLI

Do not hand-write a new service, entity or repository. Generate it, then fill in the bodies. The
CLI writes the files, registers them in DI and runs `dotnet format`.

| Command | Generates |
| ------- | --------- |
| `tada add service <Name>` | Domain interface and models, service, validators, mappings, repository, controller and tests |
| `tada add service <Name> --entity` | The above plus a database entity |
| `tada add entity <Name>` | Database entity, `IEntityTypeConfiguration`, Bogus test factory, `DbSet` registration |
| `tada add repository <Name>` | Repository interface, implementation and tests |
| `tada add infrastructure <Name>` | A new infrastructure project with a context, configuration and tests |
| `tada add github` | GitHub workflows and templates |

Useful flags on `tada add service`: `--no-validations`, `--no-repository`, `--no-controller`.

Database commands: `tada db add <Name>`, `tada db update`, `tada db remove`, `tada db revert
<Name>`, `tada db shell`.

Solution-wide settings live in `.tada`, including the namespace, the database type and the entity
id type (`Guid` by default). The CLI reads this file, so keep it in sync with the solution.

### Injection tokens

The CLI inserts generated registrations at marker comments. **Never delete, rename or reorder
these lines**, and add new registrations below them rather than in their place:

- `src/2.Infrastructure/Database/TadaSourceName.Infrastructure.Database/DatabaseContext.cs` - `DbSet` properties
- `src/2.Infrastructure/Database/TadaSourceName.Infrastructure.Database.Repositories/DependencyRegistration.cs` - repositories
- `src/2.Infrastructure/Database/TadaSourceName.Infrastructure.Database.Tests/InMemoryDatabaseContext.cs` - seed data
- `src/3.Services/TadaSourceName.Services/DependencyRegistration.cs` - services and validators
- `src/4.Presentation/TadaSourceName.Presentation.Api/Startup/DependencyRegistration.cs` - infrastructure projects

## Architecture

Four layers under `src/`, numbered by dependency order. Dependencies point inwards only.

| Layer | Projects | Contains |
| ----- | -------- | -------- |
| `1.Domain` | `.Domain.Core`, `.Domain.Services` | Shared primitives (`ApiResponse`, `PagedList`, `PatchRequest`) and, per feature, the service interface and its request/response models. No dependencies on other layers. |
| `2.Infrastructure` | `.Infrastructure.Database`, `.Infrastructure.Database.Repositories`, one project per external concern | EF Core `DatabaseContext`, entities, migrations and repositories. Depends on `Domain.Core` only. |
| `3.Services` | `.Services` | Implementations of the `Domain.Services` interfaces, FluentValidation validators and entity mappings. Depends on Domain and Infrastructure. |
| `4.Presentation` | `.Presentation.Api` | Controllers, filters, middleware and startup registration. Depends on all layers below. |

Rules that follow from this:

- A controller talks to a service interface from `Domain.Services`, never to a repository or
  `DatabaseContext` directly.
- A service talks to repositories, never to `DatabaseContext` directly.
- Database entities stay inside `2.Infrastructure`. Never return one from a service or controller;
  map it to a response model in the feature's `Mappings/DbEntityMapping.cs`.
- Adding a project reference that points outwards breaks the architecture. If a layer seems to
  need one, the code is in the wrong layer.

### Feature layout

Each feature is a folder named after its plural, consistent across layers. For a feature `Widget`:

```
src/1.Domain/TadaSourceName.Domain.Services/Widgets/IWidgetService.cs
src/1.Domain/TadaSourceName.Domain.Services/Widgets/Models/          # Create/Update/Upsert/Get/List/Delete requests and responses
src/2.Infrastructure/Database/TadaSourceName.Infrastructure.Database/Entities/Widget.cs
src/2.Infrastructure/Database/TadaSourceName.Infrastructure.Database.Repositories/Widgets/
src/3.Services/TadaSourceName.Services/Widgets/WidgetService.cs
src/3.Services/TadaSourceName.Services/Widgets/Mappings/DbEntityMapping.cs
src/3.Services/TadaSourceName.Services/Widgets/Validators/
src/4.Presentation/TadaSourceName.Presentation.Api/Controllers/v1/WidgetController.cs
```

## API conventions

- Controllers are versioned. Routes are `v{version:apiVersion}/[controller]s` and controllers live
  under `Controllers/v1`.
- Return `ApiResponse<T>` or `PagedApiResponse<T>`, never a bare model. Errors surface as
  `ApiErrorResponse` through `ExceptionHandlerFilter` and `ModelStateFilter`, so do not catch and
  reformat exceptions in a controller.
- Controllers inherit `HateoasController` and declare `SelfLinkMethodName`, `UpdateLinkMethodName`
  and `DeleteLinkMethodName`, then call `ApplyLinks` on each returned item.
- Partial updates take `PatchRequest<T>` with `[FromRequestPatch]`, which tracks which properties
  the caller actually sent. Map them with `ToEntityProperties()` rather than copying fields.
- Validation belongs in the FluentValidation validators under the service's `Validators/` folder,
  called with `ValidateAndThrowAsync` at the top of the service method. Do not validate in
  controllers.

## Testing

- xUnit throughout, with Moq for mocks and Bogus for data. Run with `just test`.
- Service tests use the generated `<Name>ServiceFixture`, which mocks the repository. Extend the
  fixture rather than rebuilding the service under test in each file.
- Repository tests use `InMemoryDatabaseContext`, seeded from the entity factories in
  `TadaSourceName.Infrastructure.Database.Tests/Factories`.
- Controller tests use `SlimApiFactory` in `TadaSourceName.Presentation.Api.Tests/Factories`, which
  hosts the presentation pipeline in memory over real HTTP with mocked services.

## Code style

Enforced by `.editorconfig`. Run `dotnet format` after generating or editing code.

- File-scoped namespaces, 4-space indentation, LF line endings, no final newline on `.cs` files.
- Braces on every `if`, `else` and loop body.
- `_camelCase` for private fields, PascalCase for public members, no single-letter variables.
- Services and controllers use primary constructors with explicit `private readonly` field
  assignments, matching the generated templates.
- `System` usings first, import groups separated by a blank line, no unused usings (IDE0005 is a
  warning).
- Nullable reference types are enabled. Use guard clauses to handle edge cases early and keep the
  happy path at the top level.
- Prefer descriptive names over comments. No emojis.

## Migrations

- Generate migrations with `just add-migration <Name>` or `tada db add <Name>`; never write the
  migration file by hand.
- Review the generated `Up` and `Down` methods before committing. Unexpected changes mean the model
  has drifted, which is worth surfacing rather than committing.
- Apply with `just update-database` (needs `just docker-up` first).

## Further reading

- [Getting started](docs/getting-started.md)
- [Architecture](docs/architecture.md)
- [Database](docs/database.md)
- [Publishing](docs/publishing.md)
