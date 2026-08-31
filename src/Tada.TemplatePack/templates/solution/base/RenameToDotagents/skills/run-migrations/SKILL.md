---
name: run-migrations
description: Apply pending EF Core database migrations to the local database. Use when the user wants to run, apply, or update migrations (bring the database schema up to date).
---

# Running Database Migrations

Apply pending migrations to the local database with `just run-migrations`.

`just run-migrations` runs the migrations project (`dotnet run` in `src/2.Infrastructure/Database/Sauron.Infrastructure.Database.Migrations.App`), which applies migrations to both the `public` schema and every tenant schema.

## Steps

1. Ensure the database is running first (migrations need PostgreSQL):

   ```
   just docker-up
   ```

   If the user already has it up, skip this.

2. Apply the migrations:

   ```
   just run-migrations
   ```

3. Report the outcome:
   - **Success**: confirm migrations applied cleanly, noting which migrations ran if the output lists them.
   - **Failure**: surface the relevant error lines (e.g. connection refused, migration conflict, pending model changes) and stop. Do not retry blindly.

## Notes

- To create a new migration before applying it, use the `create-migration` skill.
- A "connection refused"/timeout usually means PostgreSQL is not up; run `just docker-up`.
- This applies to both public and tenant schemas in one run, so no separate per-context step is needed.
