---
name: setup
description: Set up the local Sauron development environment - runs `just setup` (docker, migrations, CLI, local cert) then configures the auth environment (default dev, local SIA backend, or AU dev) based on which one the user is targeting. Use when the user wants to set up, bootstrap, or configure their local environment.
---

# Local Environment Setup

Bootstrap the local Sauron development environment and point its authentication at the environment the user is working against.

## Step 1: Run the base setup

Run the base setup recipe. This brings up Docker dependencies, applies migrations, installs the CLI, and generates the local certificate:

```
just setup
```

Wait for it to complete. If any sub-step fails (e.g. Docker not running, migration error), surface the failure to the user and stop rather than continuing to Step 2.

## Step 2: Ask which environment to target

Ask the user which backend environment they want Sauron to authenticate against. There are three choices:

- **Default dev** - `https://backend.dev.signinapp.dev` (the usual shared dev environment).
- **Local SIA backend** - a locally running SIA backend at `https://backend.signinapp.localhost`.
- **AU dev** - the Australia region dev environment at `https://backend.ap-se2.dev.signinapp.dev`.

Do not guess. Ask the user before running the environment recipe.

## Step 3: Configure the chosen environment

Run the matching recipe (each sets the relevant `dotnet user-secrets` auth service URLs):

| User's answer | Recipe |
| ------------- | ------ |
| Default dev | `just use-default-dev` |
| Local SIA backend | `just use-local-sia-backend` |
| AU dev | `just use-au-dev` |

## Step 4: Confirm

Report what ran: confirm the base setup completed and state which environment was configured (and the backend URL it now points at). If the base setup or the environment recipe reported errors, say so plainly instead of claiming success.
