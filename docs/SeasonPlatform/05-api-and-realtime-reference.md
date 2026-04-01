# API And Realtime Reference

## Existing Internal Endpoints

Current routes registered in [WebFrontendService.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.WebFrontend\WebFrontendService.cs):

- `POST /Login/IndexPB`
- `POST /AuthServer/Login/IndexPB`
- `POST /AccountManagement/Create`
- `POST /AccountManagement/SetPlayerName`
- `POST /AccountManagement/SetPassword`
- `POST /AccountManagement/SetUserLevel`
- `POST /AccountManagement/SetFlag`
- `POST /AccountManagement/ClearFlag`
- `GET /ServerStatus`
- `GET /RegionReport`
- `GET /Metrics/Performance`
- `GET|POST /ConfigEditor`

## Proposed Public Website API

- `POST /api/public/auth/register`
- `POST /api/public/auth/verify-email`
- `POST /api/public/auth/login`
- `GET /api/public/season/current`
- `GET /api/public/season/current/rewards`
- `GET /api/public/leaderboards`
- `GET /api/public/leaderboards/{slug}`
- `GET /api/public/leaderboards/{slug}/entries`
- `GET /api/public/players/{playerName}/stats`
- `POST /api/admin/season/start`
- `POST /api/admin/season/finalize`

## Example Season Response

```json
{
  "id": 1,
  "slug": "season-1",
  "name": "Season 1: Siege of Midtown",
  "status": "active",
  "startsAtUtc": "2026-06-01T10:00:00Z",
  "endsAtUtc": "2026-07-27T10:00:00Z",
  "countdownSeconds": 482991
}
```

## Example Leaderboard Response

```json
{
  "ladder": "season-score",
  "seasonId": 1,
  "updatedAtUtc": "2026-06-20T19:15:03Z",
  "entries": [
    { "rank": 1, "playerName": "PlayerOne", "score": 834200, "hero": "Cyclops" },
    { "rank": 2, "playerName": "StormMain", "score": 812110, "hero": "Storm" }
  ]
}
```

## Realtime

Recommended SignalR hub:

- `/hubs/leaderboards`

Recommended events:

- `SeasonStateUpdated`
- `LeaderboardUpdated`
- `PlayerRankChanged`
- `FeaturedContentChanged`
