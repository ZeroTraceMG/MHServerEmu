# Season Platform Documentation

This folder contains the implementation plan and operations documentation for adding a seasonal game experience to `MHServerEmu`, including:

- a public responsive website
- account registration for the game server
- public and in-game leaderboard support
- a two-month seasonal ladder loop
- deployment, scaling, backup, monitoring, and disaster recovery guidance

Documents:

1. `01-codex-development-process.md`
2. `02-delivery-roadmap.md`
3. `03-system-architecture.md`
4. `04-public-website-and-registration.md`
5. `05-api-and-realtime-reference.md`
6. `06-database-schema-and-data-flow.md`
7. `07-deployment-operations-and-dr.md`
8. `08-admin-runbook.md`
9. `09-repository-backup-structure.md`
10. `10-local-build-vs-online-strategy.md`
11. `11-wsl-linux-first-repo-layout.md`
12. `12-local-dev-and-test-runbook.md`
13. `13-seasonal-eternal-separation-design.md`

Huidige technische status:

- publieke website en API draaien lokaal
- registratie maakt direct emulatoraccounts aan
- publieke leaderboard pagina leest echte runtime data
- season metadata komt uit `Account.db`
- login routing kiest nu automatisch `Seasonal` bij een actieve season
- `Eternal` en `Seasonal` hebben aparte player-containers

Existing code and docs referenced by this plan:

- [WebFrontendService.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.WebFrontend\WebFrontendService.cs)
- [LeaderboardService.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.Leaderboards\LeaderboardService.cs)
- [LeaderboardScheduler.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.Leaderboards\LeaderboardScheduler.cs)
- [InitializeDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeDatabase.sql)
- [InitializeLeaderboardsDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeLeaderboardsDatabase.sql)
- [WebApi.md](C:\app\marvel\MHServerEmu\docs\ServerEmu\WebApi.md)
