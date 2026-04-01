# Public Website And Registration

## Objective

Build a responsive public website that:

- promotes the server
- explains the current season
- supports user registration
- exposes ladders and player profiles
- converts visitors into active players

## Information Architecture

Recommended pages:

- `/`
- `/season`
- `/leaderboards`
- `/leaderboards/{slug}`
- `/register`
- `/account`
- `/news`
- `/download`

## Registration Flow

1. Visitor opens `/register`
2. Visitor submits email, password, player name
3. Website validates availability
4. Website creates a pending registration record
5. Website calls internal account creation flow
6. Account is created in emulator account store
7. Eternal realm profile exists immediately for that account
8. Website confirms and optionally sends email

## Account And Realm Model

The public website registers a shared account.

Gameplay identity is then separated beneath the account:

- `Eternal` realm profile
- `Seasonal` realm profile for the active season

This means the registration flow should stay simple, while gameplay progression remains season-safe.

## Validation Rules

- email required and unique
- password minimum length and safe hashing
- player name uniqueness
- profanity and reserved-name checks
- rate limiting by IP and email

## Promotion Features

- season countdown banner
- featured build or featured hero articles
- patch notes
- leaderboard spotlight cards
- top player interviews
- referral and invite campaigns
- rotating homepage hero blocks during season

## Recommended Web App Structure

```text
src/
  SeasonPlatform.Web/
    Features/
      Registration/
      Seasons/
      Leaderboards/
      Profiles/
      News/
    Hubs/
      LeaderboardHub.cs
    Services/
    wwwroot/
```

## Example Registration Contract

```json
POST /api/public/auth/register
{
  "email": "player@example.com",
  "password": "StrongPassword123!",
  "playerName": "PlayerOne",
  "acceptTerms": true
}
```

```json
{
  "result": "created",
  "accountId": "200069CAB15D1001",
  "playerName": "PlayerOne",
  "seasonEligible": true
}
```

## Existing Internal Integration

Current emulator account handlers:

- `/AccountManagement/Create`
- `/AccountManagement/SetPlayerName`
- `/AccountManagement/SetPassword`

Reference:

- [WebApi.md](C:\app\marvel\MHServerEmu\docs\ServerEmu\WebApi.md)
