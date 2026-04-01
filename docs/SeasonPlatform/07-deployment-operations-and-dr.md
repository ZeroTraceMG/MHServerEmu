# Deployment, Operations, And Disaster Recovery

## Recommended Hosting Layout

Recommended stack:

- game server: Hetzner Cloud for test, Hetzner dedicated for public launch
- DNS and edge: Cloudflare
- reverse proxy: Caddy
- public website app: Linux VM or container on Hetzner
- public database: PostgreSQL on separate VM or managed provider

Rationale:

- Hetzner gives strong EU price/performance for the game server
- Cloudflare simplifies DNS, TLS edge features, and rate-limit/WAF controls
- Caddy keeps certificate management and reverse proxy config simple

## Environment Topology

### Test

- `1x` Ubuntu VM
- emulator + public website + PostgreSQL optionally colocated

### Production

- `1x` game server node
- `2x` public website nodes
- `1x` PostgreSQL node or managed PostgreSQL
- `1x` load balancer

## Website Hosting Configuration

- Ubuntu 24.04 LTS
- systemd-managed ASP.NET Core service
- Caddy reverse proxy
- Cloudflare DNS in front

## Server Deployment Strategy

### MVP

- single authoritative `MHServerEmu` node
- Caddy on same node for auth and `SiteConfig.xml`

### Scaling

- keep game authority on one node until emulator semantics are made multi-node safe
- scale public website horizontally first
- use worker-based projection updates for public ladders

## SSL And Security

- use Caddy for automatic Let's Encrypt certificates
- use Cloudflare Full (strict) if Cloudflare proxies the domain
- close all ports except required ones
- restrict dashboard/admin routes by IP or auth
- persist ASP.NET Core data protection keys
- enable rate limiting on registration and login

## Database Setup

### Emulator

- SQLite on local SSD
- backup to timestamped copies
- copy off-host nightly

### Public Website

- PostgreSQL 16+
- separate credentials per app and worker
- daily logical backup
- weekly restore verification

Example:

```bash
pg_dump -Fc -h 127.0.0.1 -U season_platform season_platform > /var/backups/season-platform/season-platform-$(date +%F).dump
```

## DNS And Domain Management

Suggested naming:

- `play.example.com`: game access and `SiteConfig.xml`
- `www.example.com`: marketing/public site
- `api.example.com`: public APIs
- `season.example.com`: public season pages

## Monitoring And Logging

Recommended:

- Grafana
- Prometheus
- Loki
- Uptime Kuma or equivalent

Track:

- node metrics
- ASP.NET request latency
- registration success/fail counts
- leaderboard projection lag
- game server region/player counts

## Failover And Disaster Recovery

### Website Node Failure

1. load balancer removes unhealthy node
2. remaining node serves traffic
3. redeploy replacement node

### Game Server Failure

1. stop client login at edge
2. restore latest SQLite backup to standby node
3. start emulator from restored state
4. update DNS or failover VIP

### Database Failure

1. restore PostgreSQL from most recent backup or promote replica
2. resume worker projections
3. verify website read consistency
