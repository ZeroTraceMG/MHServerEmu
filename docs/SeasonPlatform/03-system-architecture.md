# System Architecture

## Target Architecture

The recommended architecture is a hybrid model:

- `MHServerEmu` remains the authoritative game server
- a new public web app handles website, registration, and public leaderboard UX
- a lightweight sync layer projects season and leaderboard data into public read models

## Components

### Game Server

Current base:

- [MHServerEmu](C:\app\marvel\MHServerEmu\src\MHServerEmu)
- [MHServerEmu.WebFrontend](C:\app\marvel\MHServerEmu\src\MHServerEmu.WebFrontend)
- [MHServerEmu.Leaderboards](C:\app\marvel\MHServerEmu\src\MHServerEmu.Leaderboards)

Responsibilities:

- auth handshake
- account and character persistence
- eternal and seasonal realm metadata
- game loop
- authoritative score events
- season reward application

### Public Website App

Recommended new project:

- `src/SeasonPlatform.Web`

Recommended stack:

- ASP.NET Core 8
- Razor Pages or MVC for SSR public pages
- SignalR for realtime leaderboard updates
- REST API for registration and public reads

### Background Sync Worker

Recommended new project:

- `src/SeasonPlatform.Worker`

Responsibilities:

- consume internal leaderboard state
- project data into website read tables
- calculate derived player stats
- cache top ladders
- finalize season snapshots

### Public Data Store

Recommended:

- PostgreSQL for website and public leaderboard read models

## Repository Layout

The repository should stay `Linux-first for development`, even while the game client remains on Windows.

Recommended additions:

- `src/SeasonPlatform.Web`
- `src/SeasonPlatform.Api`
- `src/SeasonPlatform.Worker`
- `src/SeasonPlatform.Contracts`
- `src/SeasonPlatform.Database`
- `ops/linux`

Responsibilities:

- `src/SeasonPlatform.Web`
  - public responsive website
  - landing pages
  - registration UI
  - public leaderboard pages
  - account dashboard

- `src/SeasonPlatform.Api`
  - registration API
  - public leaderboard API
  - profile and season endpoints
  - SignalR hub endpoints
  - admin-only season operations

- `src/SeasonPlatform.Worker`
  - leaderboard projections
  - season rollovers
  - reward jobs
  - cache refresh

- `src/SeasonPlatform.Contracts`
  - shared DTOs
  - API contracts
  - event payloads
  - validation models

- `src/SeasonPlatform.Database`
  - SQL migrations
  - seed scripts
  - reporting queries
  - operational helpers

- `ops/linux`
  - WSL development notes
  - Ubuntu staging helpers
  - Ubuntu production environment templates

### Existing Emulator Data Stores

Current:

- SQLite account/game data
- SQLite leaderboard data

References:

- [InitializeDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeDatabase.sql)
- [InitializeLeaderboardsDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeLeaderboardsDatabase.sql)

## Data Flow

```mermaid
flowchart LR
  A["Windows Game Client"] --> B["MHServerEmu Frontend/Auth"]
  B --> C["Game Services"]
  C --> D["SQLite Account DB (Account, Player, RealmProfile, SeasonDefinition)"]
  C --> E["SQLite Leaderboard DB"]
  E --> F["Season Sync Worker"]
  D --> F
  F --> G["PostgreSQL Public DB"]
  G --> H["Public Website"]
  H --> I["SignalR Clients / Browsers"]
```

## Realm Separation Model

The agreed gameplay model is:

- one shared account login
- eternal progress stays in an eternal realm profile
- seasonal progress uses a separate seasonal realm profile
- public ladders are always filtered by `RealmType + SeasonId`

This keeps account creation simple while preventing standard progress from leaking into a fresh season.

## Development Model

Use this model by default:

1. Windows host runs the Marvel Heroes client.
2. WSL Ubuntu runs the emulator, website, API, worker, and reverse proxy.
3. Public hosting later uses Ubuntu with the same deployment shape as WSL.
