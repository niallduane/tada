---
name: run-api
description: Start the Sauron API locally and monitor it until it is serving requests. Use when the user wants to run, start, or launch the API and watch it come up.
---

# Running the Sauron API

Start the API with `just run` and monitor it until it is up (or has failed), then report status.

`just run` maps to `dotnet watch run --project ./src/4.Presentation/Sauron.Presentation.Api --launch-profile http`, which serves on `http://localhost:5213` with docs at `http://localhost:5213/docs/v1`.

## Steps

1. Ensure dependencies are running first (the API needs PostgreSQL and LocalStack):

   ```
   just docker-up
   ```

   If the user already has them up, skip this.

2. Start the API in the background so you can keep monitoring it:

   ```
   just dev
   ```

   Run this with `run_in_background: true`. `dotnet watch` stays attached and keeps running, so do not wait on it in the foreground.

3. Monitor startup by polling the background task output. Watch for one of these outcomes:
   - **Up**: a line like `Now listening on: http://localhost:5213` and `Application started`.
   - **Build/runtime failure**: `Build FAILED`, an unhandled exception, or the process exiting.
   - **Port in use**: `Failed to bind to address http://localhost:5213` (address already in use) means an instance is likely already running.

   Confirm readiness with a health check against the docs endpoint:

   ```
   curl -s -o /dev/null -w "%{http_code}" http://localhost:5213/docs/v1
   ```

   A `200` (or any HTTP response) means the API is serving.

4. Report the outcome:
   - If up: state that the API is running at `http://localhost:5213`, docs at `http://localhost:5213/docs/v1`, and that `dotnet watch` will hot-reload on file changes.
   - If it failed: surface the relevant error lines from the output and stop. Do not retry blindly.

## Notes

- `dotnet watch` recompiles and restarts on source changes; a rebuild in the output is normal, not a crash.
- Leave the background task running so the user can keep using the API. Only stop it if the user asks.
- For the background tasks worker (event/SQS processing), the separate recipe is `just dev-bg`. This skill covers only the API.
- If startup fails with a missing config/secrets error, the API needs user secrets set up (see `docs/getting-started.md`).
