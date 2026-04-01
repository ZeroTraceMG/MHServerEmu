# Database Schema And Data Flow

## Existing SQLite Schemas

### Game/Account Database

Current tables from [InitializeDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeDatabase.sql):

- `Account`
- `Player`
- `RealmProfile`
- `SeasonDefinition`
- `Avatar`
- `TeamUp`
- `Item`
- `ControlledEntity`
- `Guild`
- `GuildMember`

### Leaderboard Database

Current tables from [InitializeLeaderboardsDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeLeaderboardsDatabase.sql):

- `Leaderboards`
- `Instances`
- `Entries`
- `MetaEntries`
- `Rewards`

## Recommended New Public Database

Use PostgreSQL for public web features and read models.

Recommended tables:

- `web_users`
- `web_sessions`
- `season_definitions`
- `season_player_profiles`
- `season_score_events`
- `season_leaderboard_snapshots`
- `season_rewards`
- `player_public_profiles`
- `news_posts`
- `audit_events`

## Proposed Schema

```sql
create table season_definitions (
    id bigserial primary key,
    slug text not null unique,
    name text not null,
    status text not null,
    starts_at_utc timestamptz not null,
    ends_at_utc timestamptz not null,
    rewards_config jsonb not null,
    featured_content_config jsonb not null,
    created_at_utc timestamptz not null default now()
);

create table season_player_profiles (
    season_id bigint not null references season_definitions(id) on delete cascade,
    player_db_guid bigint not null,
    player_name text not null,
    current_score bigint not null default 0,
    highest_rank integer,
    last_score_at_utc timestamptz,
    primary key (season_id, player_db_guid)
);
```

## Synchronization Model

1. game event happens in emulator
2. event is scoped to realm type and season id
3. leaderboard update or season score event emitted
4. worker reads authoritative state
5. worker writes projection rows into PostgreSQL
6. public website reads from PostgreSQL
7. SignalR broadcasts projection changes

## Runtime Separation Rule

Within the emulator database:

- `Account` remains shared
- `RealmProfile` determines eternal vs seasonal context
- `Player` will become realm-aware
- `Avatar`, `Item` and `TeamUp` follow the selected player container

## Backup Model

### Emulator SQLite

- use existing backup flow in [SQLiteDBManager.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\SQLiteDBManager.cs)
- add off-host file copy
- keep multiple restore points

### PostgreSQL

- nightly logical backup with `pg_dump`
- weekly full snapshot
- WAL archiving if managed HA or PITR is needed
