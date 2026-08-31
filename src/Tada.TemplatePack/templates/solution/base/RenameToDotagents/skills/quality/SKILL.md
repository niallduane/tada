---
name: quality
description: Check the current branch's changes against the project coding standards and report findings. Read-only analysis, no changes made. Use when the user wants to review branch quality, check coding standards, or audit changed files before a PR. Accepts an optional file path argument to scope the check to a single file.
---

# Quality Check

Analyse the changes on the current branch against Sauron's coding standards and architecture guidelines, then report what conforms and what does not.

**This is a read-only analysis task. Do NOT modify, format, or fix any files. Do NOT use plan mode. Just check and report.**

## Step 1: Determine what changed

An optional argument scopes the check to a single file (a path relative to the repo root). If provided, use it as `<file>` below; otherwise omit the pathspec to cover the whole branch.

Gather the changes with two commands:

1. Committed changes on this branch versus `main`:

   ```
   git diff origin/main...HEAD -- <file>
   ```

   (Omit `-- <file>` when no argument was given.)

2. New, untracked C# files not yet committed:

   ```
   git ls-files --others --exclude-standard '*.cs'
   ```

   When a `<file>` argument is given, restrict this to that path.

Read the full content of any changed or new files you need context on before judging them. If there are no changes, report that plainly and stop.

## Step 2: Load the standards

Check the changes against, in order of precedence:

1. **Project instructions** in `CLAUDE.md` (the "Code Style" section) and the user's global rules (naming, guard clauses, no single-letter variables, descriptive names over comments, etc.).
2. **`docs/Development Guidelines/*.md`** - detailed coding standards (e.g. `coding-standards.md`: singular enums, repository function naming conventions).
3. **`docs/architecture/*.md`** - architectural references (e.g. `architecture.md`, `database.md`, `api-responses.md`, `authorization.md`, `events-system.md`). Consult the ones relevant to the files that changed.

Read the specific guideline/architecture docs that relate to the changed files rather than assuming their contents.

## Step 3: Run the formatter (verify only)

Run `dotnet format` in verify-only mode so it **reports** formatting violations without changing any files (this keeps the skill read-only):

```
dotnet format --verify-no-changes --verbosity diagnostic
```

- A zero exit code means the whole solution is already correctly formatted.
- A non-zero exit code means there are formatting violations. Each is printed with a `file(line,col)` location and a rule id (e.g. `WHITESPACE`, `IDE0005`). Capture these to fold into the report.
- Only surface violations that fall within the changed/new files from Step 1. `dotnet format` reports across the whole solution, so filter its output to the files in scope and ignore pre-existing violations in untouched files.
- If `dotnet format` cannot run (e.g. build/restore error), note that in the report rather than silently skipping it, and continue with the manual assessment.

Do **not** run `dotnet format` without `--verify-no-changes`; that would modify files and break the read-only contract.

## Step 4: Assess

For each changed file, check for adherence to the standards, including (non-exhaustive):

- **Naming**: PascalCase public members, `_camelCase` private fields, no single-letter variables, descriptive repository method names (`getUserById`, `findUserByEmail`, not `fetchUser`), singular enums (`Color.Red`).
- **Structure**: file-scoped namespaces, guard clauses handling edge cases early, primary constructors with explicit field assignments in services, braces on all `if`/`else`/`foreach` blocks.
- **Types**: nullable reference types used correctly (`?`), no casting `null` to nullable types.
- **Imports**: `System` first then project namespaces, no `using` directives already covered by implicit/global usings, no IDE0005 unnecessary usings.
- **Error handling**: `OrThrow` validation methods for existence checks.
- **Architecture**: Clean Architecture layer boundaries, correct DbContext (tenant vs public) usage, `noun:verb` event naming, API response conventions, authorization patterns - as relevant to the changed files.
- **Formatting**: 4-space indentation, LF line endings, no trailing final newline on `.cs` files. Any violation reported by `dotnet format` in Step 3 is a **Must fix** formatting finding.
- **General**: descriptive names over comments, no emojis, no em dashes.

## Step 5: Report

Produce a concise report. Do not make any edits. Structure it as:

1. **Summary** - one line: files checked and overall verdict (e.g. "3 files checked - 2 issues found").
2. **Findings** - grouped by file. For each finding give:
   - `file:line` reference (clickable)
   - the standard it breaches (cite the source doc/section)
   - a short description and the suggested fix
   - severity: **Must fix** (breaks a stated rule) or **Consider** (style/judgement call)
3. **Clean** - list files that fully conform, if any.

If everything conforms, say so plainly. Do not invent issues to fill the report.
