# Delivery Roadmap

## Product Scope

The first release should deliver:

- public responsive website
- user registration into the server ecosystem
- public and internal leaderboard visibility
- a two-month seasonal ladder
- end-of-season reward distribution
- production deployment and operator tooling

## MVP Boundaries

The MVP does not require:

- brand-new client UI screens
- new art assets
- brand-new maps
- custom launcher

The MVP does require:

- public marketing pages
- registration and account claim flow
- season overview page
- live leaderboard pages
- server-side season progression

## Workstreams

### Public Website

- landing page
- season explainer page
- registration page
- leaderboard pages
- account dashboard page
- admin page behind auth

### Registration

- website registration form
- email verification or invite code mode
- server account creation integration
- player name reservation rules
- anti-abuse rate limits

### Leaderboards

- internal season-scoped leaderboards
- public leaderboard API
- realtime updates via SignalR
- player profile stats
- end-of-season snapshots

### Seasonal Gameplay

- season start/end window
- fresh seasonal participation model
- shared account with separate eternal and seasonal realm profiles
- realm-aware player persistence
- score model
- weekly featured content
- reward payout process

### Operations

- deployment assets
- Caddy reverse proxy config
- systemd services
- backup jobs
- monitoring
- incident runbook

## Milestones

### Milestone 1: Architecture Complete

- data model approved
- provider choices approved
- public API surface approved
- repo structure documented

### Milestone 2: Website Beta

- landing page online
- registration works
- auth/session works
- mobile layout passes smoke tests

### Milestone 3: Leaderboard Beta

- public leaderboard pages online
- internal score ingestion works
- realtime updates visible
- player stats available

### Milestone 4: Season Beta

- season state table and admin controls implemented
- realm profile metadata implemented
- public website reads season metadata from the runtime database
- seasonal and eternal separation design validated against runtime data
- dry-run start and finalize commands implemented
- reward simulation works

### Milestone 4A: Realm Split Foundation

- shared account model remains intact
- eternal realm profiles created for existing accounts
- seasonal realm profiles can be created for an active season
- public API exposes realm overview stats
- login routing can now choose the seasonal realm automatically for an active season

### Milestone 4B: Realm-Aware Persistence

- player load/save becomes realm-aware
- seasonal and eternal player contexts stop sharing the same persistence bucket
- character creation can target the active seasonal realm
- ladders and score events are filtered by realm + season id

### Milestone 5: Production Launch

- domain, SSL, DNS, backups, monitoring active
- failover and restore steps tested
- operator handbook complete
