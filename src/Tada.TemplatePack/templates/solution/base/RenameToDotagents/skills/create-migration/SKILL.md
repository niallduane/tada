---
name: create-migration
description: Create an EF Core migration for a new or changed database entity, choosing the tenant or public context automatically. Use when the user adds or edits a database entity/model and needs a migration generated.
---

# Creating a Database Migration

Generate an EF Core migration for a database entity change, picking the correct DbContext based on whether the entity is **tenant-specific** or **global (public)**.

Sauron uses schema-per-tenant isolation with two contexts:

- **`TenantDatabaseContext`** -> per-tenant schemas (account-specific data). Recipe: `just add-tenant-migration <Name>`.
- **`PublicDatabaseContext`** -> shared `public` schema (global data). Recipe: `just add-public-migration <Name>`.

## Step 1: Identify the changed entity

Determine which entity was created or modified (the class under `src/2.Infrastructure/Database/Sauron.Infrastructure.Database/Entities/`). If unclear, check the git diff or ask the user.

## Step 2: Decide tenant vs public

The rule mirrors how the contexts register their entities (via `ApplyConfigurationsFromAssembly` filtered on `IGlobalEntityConfiguration`):

- **Public** if the entity is a global entity, i.e. any of:
  - It lives in the `Entities/Public/` folder / `...Entities.Public` namespace (e.g. `GlobalAccount`), **or**
  - Its EF configuration implements `IGlobalEntityConfiguration`, **or**
  - It derives from `GlobalTimestampedEntity`.
  These map to the shared `public` schema.

- **Tenant** for everything else. All account-scoped entities in the root `Entities/` folder (e.g. `Booking`, `Resource`, `Space`, `User`, `Category`, `RecurringBooking`) map to per-tenant schemas.

If a single change touches both a global and a tenant entity, generate **two** migrations (one per context).

To confirm an entity's classification, check its configuration class:

```
rg -l "IGlobalEntityConfiguration" src/2.Infrastructure/Database/Sauron.Infrastructure.Database
```

An entity whose configuration is in that list is public; otherwise it is tenant.

## Step 3: Name the migration

Use a descriptive PascalCase name reflecting the change, e.g. `AddCompanionFlagToBooking`, `CreateSpaceMapTable`, `AddIndexToResourceName`. No spaces.

## Step 4: Run the recipe

- Tenant entity:

  ```
  just add-tenant-migration <MigrationName>
  ```

- Public entity:

  ```
  just add-public-migration <MigrationName>
  ```

Both run `dotnet ef migrations add` against the respective context and write to `Migrations/Tenant` or `Migrations/Public`.

## Step 5: Verify

- Confirm the new migration files appear under the expected `Migrations/Tenant` or `Migrations/Public` directory.
- Review the generated `Up`/`Down` methods to ensure they match the intended change (and no unexpected model drift is included).
- Do **not** run the migration as part of this skill. Applying it is a separate step (`just run-migrations`); mention it to the user if they want to apply it.

## Notes

- If `dotnet ef` reports pending model changes for an entity you did not expect, the model has drifted; surface this rather than committing an unintended migration.
- Migrations must ultimately be applied to both public and tenant schemas as appropriate (handled by `just run-migrations`).
