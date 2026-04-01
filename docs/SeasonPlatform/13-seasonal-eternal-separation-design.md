# Seasonal / Eternal Separation Design

## Doel

De gebruiker houdt één login, maar gameplay wordt gescheiden in twee realms:

- `Eternal`
- `Seasonal`

Dit voorkomt dat bestaande progressie, inventory en currency direct een nieuw seizoen vervuilen.

## Huidige Structuur

De huidige accountdatabase is account-centrisch:

- `Account`
- `Player`
- `Avatar`
- `TeamUp`
- `Item`
- `ControlledEntity`

Belangrijk:

- `Account.Id` is nu de stabiele speler-id
- `Player.DbGuid` hangt 1-op-1 onder `Account.Id`
- alle avatars, items en team-ups hangen uiteindelijk onder die ene player-container

Dat betekent:

- de huidige opslag is nog niet realm-aware
- `Player`, `Avatar`, `Item` en `TeamUp` moeten realm- of season-bewust worden

## Kernkeuze

We laten dit expres zo:

- account gedeeld
- authenticatie gedeeld
- e-mail/wachtwoord gedeeld

Maar we scheiden dit:

- player progressie
- avatars
- inventory
- team-ups
- season-ladders
- seasonal currency / seasonal score

## Gewenst Model

### Account

Blijft vrijwel gelijk:

- `Id`
- `Email`
- `PlayerName`
- `PasswordHash`
- `Salt`
- `UserLevel`
- `Flags`

### Nieuwe Realm Metadata

Nieuwe tabel:

```text
RealmProfile
- RealmProfileId
- AccountId
- RealmType           (0 = Eternal, 1 = Seasonal)
- SeasonId            (null voor Eternal, gevuld voor Seasonal)
- DisplayName         (optioneel)
- CreatedAtUtc
- LastPlayedAtUtc
- MigrationState      (Active, PendingMerge, Merged, Archived)
```

Doel:

- één account kan een eternal profiel en één actief seasonal profiel hebben
- seizoen-id hangt aan het seasonal profiel, niet aan het account

### Player Data

In plaats van één `Player` per account willen we één `Player` per realmprofiel.

Nieuwe richting:

```text
Player
- DbGuid
- RealmProfileId
- ArchiveData
- StartTarget
- AOIVolume
- GazillioniteBalance
- LastLogoutTime
```

Belangrijk:

- `DbGuid` blijft de container-id voor entity-opslag
- `RealmProfileId` wordt de functionele eigenaar
- de oude 1-op-1 koppeling `Player.DbGuid == Account.Id` moet losgelaten worden

## Entity Opslag

De huidige entity-tabellen kunnen grotendeels blijven:

- `Avatar`
- `TeamUp`
- `Item`
- `ControlledEntity`

Waarom:

- ze hangen al aan `ContainerDbGuid`
- als `Player` realm-aware wordt, dan worden child-entities dat automatisch ook

Dat is de schoonste migratie, omdat we niet meteen overal extra realmkolommen hoeven te forceren.

## Leaderboards

Leaderboards mogen nooit alleen op account of playernaam filteren.

Nieuwe vereiste:

```text
Leaderboard scope =
- RealmType
- SeasonId
- LeaderboardType
```

Nieuwe richting voor leaderboard metadata:

```text
SeasonLeaderboard
- LeaderboardId
- SeasonId
- RealmType
- PrototypeName
- StartsAtUtc
- EndsAtUtc
- Status
```

Entries:

```text
SeasonLeaderboardEntry
- LeaderboardEntryId
- LeaderboardId
- RealmProfileId
- PlayerDbGuid
- Score
- HighScore
- UpdatedAtUtc
```

## Waarom niet alleen een IsSeasonal vlag?

Dat is te zwak, omdat dan dit misgaat:

- eternal inventory kan lekken naar seasonal
- eternal currency kan seasonal starten vervuilen
- player archive data blijft gemixt
- season end migratie wordt onduidelijk

Dus:

- niet alleen een accountflag
- niet alleen een characterflag zonder aparte player-container

## Karakterselectie

De gameflow moet uiteindelijk dit doen:

1. login met account
2. server bepaalt actieve realms voor dat account
3. client krijgt aparte lijsten voor:
   - eternal characters
   - seasonal characters
4. create character flow kiest expliciet realm

Voor eerste implementatie kan dat ook eenvoudiger:

- als seizoen actief is, nieuwe characters standaard in `Seasonal`
- bestaande characters blijven `Eternal`

Later kan de UI-selectie mooier.

## Einde Van Het Seizoen

Aan het einde van een seizoen:

1. season status gaat naar `finalizing`
2. writes naar seasonal ladders stoppen
3. final snapshot wordt genomen
4. rewards worden berekend en uitgekeerd
5. seasonal `RealmProfile` gaat naar `PendingMerge`
6. seasonal player/avatars/items worden gemigreerd naar eternal status
7. season wordt `archived`

Belangrijk:

- data niet weggooien
- eerst snapshot, dan merge

## Aanbevolen Implementatievolgorde

### Fase 1

- `SeasonDefinition` toevoegen
- `RealmType` enum toevoegen
- `RealmProfile` model + DB schema toevoegen

### Fase 2

- `Player` losmaken van directe `Account.Id` binding
- `LoadPlayerData()` en `SavePlayerData()` realm-aware maken

### Fase 3

- character creatie koppelen aan actief realmprofiel
- seasonal player data apart opslaan

### Fase 4

- leaderboards scopen op `SeasonId + RealmType`
- publieke site filters uitbreiden

### Fase 5

- season end merge flow
- reward distribution

## Concrete Codeplekken

Waarschijnlijk eerste uitbreidingen in:

- [DBAccount.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\Models\DBAccount.cs)
- [DBPlayer.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\Models\DBPlayer.cs)
- [SQLiteDBManager.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\SQLiteDBManager.cs)
- [InitializeDatabase.sql](C:\app\marvel\MHServerEmu\src\MHServerEmu.DatabaseAccess\SQLite\Scripts\InitializeDatabase.sql)
- [AccountManager.cs](C:\app\marvel\MHServerEmu\src\MHServerEmu.PlayerManagement\Players\AccountManager.cs)

## Praktische Eerste Stap

De eerste echte codewijziging moet niet meteen de hele migratie zijn.

De juiste eerste stap is:

1. nieuwe schema-objecten toevoegen
2. realm metadata toevoegen
3. nog niets breken aan bestaande eternal flow
4. seasonal flow ernaast opbouwen

Dus:

- eerst additive schema change
- daarna realm-aware load/save
- pas daarna character routing

## Huidige Status

Deze fundering staat nu al in de repo:

- `SeasonDefinition` bestaat in de accountdatabase
- `RealmProfile` bestaat in de accountdatabase
- `Player` heeft nu `RealmProfileId`
- `Eternal` realmprofielen worden automatisch aangemaakt voor accounts
- dev-seed maakt ook `Seasonal` realmprofielen aan voor `season-001`

Belangrijk:

- een `Seasonal` realmprofiel krijgt een eigen `PlayerDbGuid`
- die `PlayerDbGuid` wijst naar een aparte `Player` container
- daarmee is de technische scheiding tussen `Eternal` en `Seasonal` voor player-opslag voorbereid

Wat nog niet af is:

- character creatie is nog niet realm-aware
- character selectie is nog niet realm-aware
- live gameplay schrijft nog niet per gekozen realm weg
- de client kiest nog niet zelf tussen `Eternal` en `Seasonal`

## Eerstvolgende Bouwstap

De volgende echte implementatiestap is daarom:

1. actief realmprofiel bepalen bij login of character flow
2. `LoadPlayerData()` laten laden op basis van gekozen realm
3. `SavePlayerData()` laten wegschrijven naar de juiste seasonal of eternal player-container
4. daarna pas character routing en season-only ladders verder trekken

## Nieuwe Tussenstap Die Nu Klaar Staat

De servercode kan nu al een actief realm markeren op accountniveau:

- `DBAccount.ActiveRealmProfileId`
- `DBAccount.ActiveRealmType`
- `DBAccount.ActiveSeasonId`

En de player-opslag respecteert dat nu:

- `LoadPlayerData()` laadt op basis van het actieve realmprofiel
- `SavePlayerData()` schrijft terug naar datzelfde realmprofiel
- zonder actieve realm valt de flow veilig terug naar `Eternal`

Daarmee kunnen we de volgende stap bouwen zonder de bestaande live flow te breken:

- eerst realmkeuze in login of character flow
- daarna pas echte seasonal character opslag

## Huidige Login Routing

De server gebruikt nu deze veilige default:

- als er een `active` season bestaat, route login naar een seasonal realm
- als dat seasonal realm nog niet bestaat, wordt het aangemaakt
- als er geen actieve season is, blijft login op `Eternal`

Dat betekent:

- de basis voor seasonal loginrouting staat nu al in de backend
- character routing en UI-selectie zijn nog de volgende stap
