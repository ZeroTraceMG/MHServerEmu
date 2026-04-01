# Codex Development Process

## Goal

Use Codex as the primary implementation partner for a seasonal platform that extends `MHServerEmu` with:

- a public website
- account registration
- public and internal leaderboards
- a seasonal score and reward loop
- production deployment automation

## Working Model

Codex should be used in short, verifiable phases. Each phase must end with:

- code committed to a feature branch
- docs updated
- tests or smoke checks run
- a rollback path defined

## Branch Strategy

- `main`: stable baseline
- `codex/season-platform-foundation`: architecture, docs, shared contracts
- `codex/season-platform-web`: public website and API
- `codex/season-platform-realtime`: SignalR leaderboard streaming
- `codex/season-platform-season-core`: season state, scoring, rewards
- `codex/season-platform-ops`: deployment, monitoring, backup, infra scripts

## Codex Workflow

1. Start with an issue or scope file.
2. Ask Codex to inspect the codebase first.
3. Require Codex to update docs together with code changes.
4. Require one bounded deliverable per turn where possible.
5. Require verification output after every change.
6. Require migration notes for schema or config changes.

## Recommended Prompt Pattern

Implementation:

```text
Inspect the existing code first. Then implement <feature>.
Constraints:
- preserve existing server behavior
- add/update tests
- update docs in docs/SeasonPlatform
- do not revert unrelated changes
- provide exact files changed and validation steps
```

Operations:

```text
Inspect the existing deployment assumptions first. Then create production-ready
deployment assets for <component>.
Constraints:
- Linux-first
- Caddy reverse proxy
- systemd service units
- health checks and rollback notes
- update docs/SeasonPlatform/07-deployment-operations-and-dr.md
```

## Phase Gates

### Gate 1: Foundation

- season domain model
- public API contracts
- website architecture decision
- data storage decision
- leaderboard ownership model

### Gate 2: Internal Validation

- local Windows client against Linux-backed server works
- registration API works
- leaderboard sync works
- admin dashboard can inspect season state

### Gate 3: Public Beta

- domain and SSL live
- rate limits enabled
- backups running
- monitoring live
- recovery runbook written

### Gate 4: Season Launch

- season timers configured
- rewards configured
- featured regions configured
- support/admin runbook signed off

## Definition of Done

A feature is only done when all of the following are true:

- implementation merged
- operator docs updated
- config examples updated
- migrations documented
- failure modes listed
- smoke tests described
