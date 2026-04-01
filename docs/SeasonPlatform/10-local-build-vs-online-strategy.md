# Local Build Vs Online Strategy

## Short Answer

Build this project `local first`, then move to a small `online staging` environment, and only after that to `production`.

For this specific platform, building directly on a public production server is the wrong default because there are too many moving parts:

- the game server
- the public website
- registration and authentication
- realtime leaderboard updates
- seasonal data resets
- reverse proxy and SSL
- DNS and domain cutover

If these are all changed for the first time on a public host, debugging becomes slower and riskier.

## Recommended Environment Model

Use three environments.

### 1. Local Development

Purpose:

- daily development
- UI work
- API work
- database schema changes
- leaderboard logic tests
- season simulation tests

Recommended local setup:

- Windows host for the game client
- WSL2 Ubuntu for the Linux server runtime
- local Caddy reverse proxy
- SQLite for fast iteration
- public website running locally on a separate dev port

What should be validated locally:

- registration flow
- login and session handling
- leaderboard write path
- leaderboard realtime updates
- season start and end logic
- reward distribution dry runs
- responsive website layout

### 2. Online Staging

Purpose:

- internet-reachable integration testing
- DNS, SSL, and reverse proxy validation
- registration tests with real domains
- load and soak testing
- admin runbook validation

Recommended staging host:

- one Hetzner Cloud Linux VM
- Ubuntu 24.04 LTS
- Caddy or nginx
- SQLite for first staging, PostgreSQL if concurrency grows

What should be validated in staging:

- domain and SSL
- rate limiting
- cross-origin and websocket behavior
- SignalR realtime updates
- backup jobs
- restore procedure
- dashboards and alerts

### 3. Production

Purpose:

- live public website
- live registration
- seasonal ladders
- reward distribution

Recommended production split:

- website/API host
- game server host
- optional separate database host later

For the first production launch, a single Linux host is acceptable if the user count is still small and the deployment is well monitored. As the season platform grows, split the public website/API from the game server so web traffic spikes do not interfere with gameplay services.

## Why Local First Is Better

### Lower Cost

You can validate most of the platform locally before paying for a public environment.

### Faster Iteration

Codex can patch code, restart services, and inspect logs immediately without waiting on remote deployment.

### Safer Data Changes

Season resets, leaderboard recalculation, and registration changes are easier to test against disposable local databases.

### Better UI Throughput

Responsive website work is much faster when inspected locally in a browser with dev tools.

## What Should Not Stay Local Too Long

Do not keep these only in local development:

- TLS and certificate handling
- DNS and domain routing
- public registration hardening
- rate limiting
- websocket and reverse proxy behavior
- backup and restore drills
- monitoring and alerting

These must be validated online in staging before launch.

## Concrete Build Order

### Phase 1: Local Foundation

Build locally first:

- website shell
- design system
- registration form
- backend registration endpoint
- leaderboard API
- season data model
- local realtime updates

Deliverables:

- working local website
- local registration into the emulator account system
- local leaderboard read and write flow

### Phase 2: Local Season Simulation

Add:

- season configuration
- season clocks
- reset scripts
- reward distribution dry run
- admin controls

Deliverables:

- simulated season lifecycle on a local database
- verified ladder updates
- repeatable seed data

### Phase 3: Online Staging

Deploy:

- public website
- API
- reverse proxy
- SSL
- domain
- monitoring
- nightly backups

Deliverables:

- public staging URL
- working registration
- realtime leaderboard over the internet
- tested restore path

### Phase 4: Production Launch

Launch:

- production domain
- production game server
- production website and API
- alerting
- operator runbooks

Deliverables:

- season-ready public platform
- documented rollback
- documented failover steps

## Practical Recommendation For This Project

Use this exact order:

1. Finish the website and leaderboard feature set locally.
2. Keep the game client on Windows and the server stack on local WSL/Linux during development.
3. Bring the website and API to an online staging VM before opening public registration.
4. Run at least one full fake season in staging.
5. Only then bring the public server online.

## Decision Summary

For this project, `local first` is the best choice.

The right deployment path is:

`local development -> online staging -> production`

Do not build the first working version directly on a public server unless the goal is only a throwaway technical test.
