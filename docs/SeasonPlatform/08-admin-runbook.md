# Admin Runbook

## Daily Checks

- website reachable
- auth route reachable
- public leaderboard pages updating
- registration requests succeeding
- no failed backup jobs

## Local Dev Shortcuts

- full local stack start: [StartEverythingInteractive.bat](C:\app\marvel\MHServerEmu\StartEverythingInteractive.bat)
- full local stack stop fallback: [StopEverything.bat](C:\app\marvel\MHServerEmu\StopEverything.bat)
- website + api only: [StartSeasonPlatformLocal.bat](C:\app\marvel\MHServerEmu\StartSeasonPlatformLocal.bat)
- seed leaderboard dev data: [SeedLeaderboardDev.bat](C:\app\marvel\MHServerEmu\SeedLeaderboardDev.bat)

## Pre-Season Checklist

- create season row
- set start/end dates
- verify featured content configuration
- verify rewards configuration
- run dry-run leaderboard snapshot
- publish season announcement

## During Season

- monitor top ladders
- monitor projection lag
- inspect registration abuse
- rotate featured content weekly
- post news/promotions updates

## End Of Season

1. set season state to `finalizing`
2. freeze score writes or create final snapshot
3. run reward preview
4. validate top ranks
5. execute reward payout
6. archive season pages
7. open next season registration window
