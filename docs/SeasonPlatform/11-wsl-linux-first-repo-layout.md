# WSL Linux-First Repo Layout

## Goal

Keep all new platform work aligned with the later Ubuntu hosting target while still allowing local playtesting from Windows.

## Layout

```text
MHServerEmu/
  docs/
    SeasonPlatform/
  ops/
    linux/
    caddy/
    systemd/
    backups/
    deploy/
  src/
    MHServerEmu/
    MHServerEmu.WebFrontend/
    MHServerEmu.Leaderboards/
    SeasonPlatform.Web/
    SeasonPlatform.Api/
    SeasonPlatform.Worker/
    SeasonPlatform.Contracts/
    SeasonPlatform.Database/
```

## Environment Responsibilities

### Windows

- game client
- browser for testing
- optional PowerShell wrappers

### WSL Ubuntu

- emulator runtime
- Caddy reverse proxy
- website app
- API app
- worker services
- local development databases

## Recommended Build Sequence

1. Create `SeasonPlatform.Contracts`.
2. Create `SeasonPlatform.Api`.
3. Create `SeasonPlatform.Web`.
4. Create `SeasonPlatform.Worker`.
5. Add `SeasonPlatform.Database` migrations and seed scripts.
6. Add Linux deployment assets under `ops`.

## Local Runtime Shape

Use separate ports in WSL during development:

- `8080` emulator dashboard and internal frontend
- `5000` public API
- `5001` public web app
- `443` Caddy public entrypoint

Suggested local flow:

- `https://localhost/` -> public website
- `https://localhost/api/*` -> public API
- `https://localhost/live/*` -> SignalR
- `http://localhost:8080/Dashboard/` -> emulator dashboard

## Practical Rule

Do not add new public player-facing website code into the existing emulator dashboard assets unless the feature is explicitly server-admin-only.
