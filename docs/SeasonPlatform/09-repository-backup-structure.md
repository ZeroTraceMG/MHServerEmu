# Repository Backup Structure

## Objective

Keep the project in Git with a structure that clearly separates:

- source code
- documentation
- database scripts
- operations and deployment assets
- environment examples

## Recommended Repository Layout

```text
MHServerEmu/
  docs/
    SeasonPlatform/
    ServerEmu/
    Setup/
  src/
    MHServerEmu/
    MHServerEmu.WebFrontend/
    MHServerEmu.Leaderboards/
    SeasonPlatform.Web/      # proposed
    SeasonPlatform.Worker/   # proposed
  ops/
    caddy/
    systemd/
    backups/
    monitoring/
    deploy/
  db/
    sqlite/
    postgres/
    migrations/
  config/
    examples/
    production/
```

## Commit These

- all source code
- SQL initialization scripts
- schema migrations
- deployment templates
- docs
- non-secret config examples

## Do Not Commit These

- real secrets
- production API keys
- real TLS private keys
- live SQLite DB files
- generated backups
- crash dumps

## Suggested `.gitignore` Additions

```gitignore
Data/*.db
Data/*.db.*
Data/Web/ApiKeys.json
CrashReports/
backups/
*.pfx
*.key
*.crt
```
