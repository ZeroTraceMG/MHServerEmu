# Local Dev And Test Runbook

## Doel

Deze runbook beschrijft de huidige lokale workflow voor:

- emulator
- publieke website
- publieke API
- registratie
- leaderboard testdata

## Snelle Start

Voor de complete lokale stack:

1. start [StartEverythingInteractive.bat](C:\app\marvel\MHServerEmu\StartEverythingInteractive.bat)
2. wacht tot de website opent
3. stop later met `Ctrl+C`

Fallback stop:

- [StopEverything.bat](C:\app\marvel\MHServerEmu\StopEverything.bat)

Alleen website + API:

1. start [StartSeasonPlatformLocal.bat](C:\app\marvel\MHServerEmu\StartSeasonPlatformLocal.bat)
2. stop met [StopSeasonPlatformLocal.bat](C:\app\marvel\MHServerEmu\StopSeasonPlatformLocal.bat)

## Pagina's

- website: `http://127.0.0.1:5001/`
- season: `http://127.0.0.1:5001/Season`
- leaderboards: `http://127.0.0.1:5001/Leaderboards`
- register: `http://127.0.0.1:5001/Register`
- api health: `http://127.0.0.1:5000/health`
- emulator dashboard: `http://localhost:8080/Dashboard/`

## Registratie

De publieke registratiepagina maakt direct een emulatoraccount aan via de emulator web API.

Voorwaarde:

- de emulator moet draaien op `http://localhost:8080`

Huidige flow:

1. gebruiker vult email, player name en wachtwoord in
2. website post naar `SeasonPlatform.Api`
3. API maakt direct een account aan in de emulator

## Leaderboard Testdata

Als de leaderboarddatabase nog leeg is, seed dev data met:

- [SeedLeaderboardDev.bat](C:\app\marvel\MHServerEmu\SeedLeaderboardDev.bat)

Als je season metadata lokaal wilt testen:

- [SeedSeasonMetadataDev.bat](C:\app\marvel\MHServerEmu\SeedSeasonMetadataDev.bat)

Dat maakt of vult:

- [Leaderboards.db](C:\app\marvel\MHServerEmu\src\MHServerEmu\bin\x64\Release\net8.0\Data\Leaderboards\Leaderboards.db)
- season metadata in [Account.db](C:\app\marvel\MHServerEmu\src\MHServerEmu\bin\x64\Release\net8.0\Data\Account.db)

Daarna:

1. herstart [StartSeasonPlatformLocal.bat](C:\app\marvel\MHServerEmu\StartSeasonPlatformLocal.bat) of [StartEverythingInteractive.bat](C:\app\marvel\MHServerEmu\StartEverythingInteractive.bat)
2. open `http://127.0.0.1:5001/Leaderboards`

Wat de season seed nu ook doet:

- zet `season-001` op `active`
- maakt seasonal realmprofielen aan
- geeft seasonal realmprofielen een eigen `PlayerDbGuid`
- koppelt die aan een aparte `Player` container

Daardoor geldt lokaal nu al:

- login routeert standaard naar `Seasonal` als er een actieve season is
- `Eternal` en `Seasonal` delen niet meer dezelfde player-container
- avatarbibliotheek en inventorydata volgen daardoor automatisch het actieve realm

## Game Client

Gebruik de runtime client starters:

- [StartClient.bat](C:\app\marvel\MHServerEmu\src\MHServerEmu\bin\x64\Release\net8.0\StartClient.bat)
- [StartClientAutoLogin.bat](C:\app\marvel\MHServerEmu\src\MHServerEmu\bin\x64\Release\net8.0\StartClientAutoLogin.bat)

Belangrijk:

- de client gebruikt nu `127.0.0.1/SiteConfig.xml`
- dit voorkomt het eerdere `localhost` / WSL routingprobleem

## Bekende Verwachtingen

- `StartEverythingInteractive.bat` buildt eerst de season platform projecten
- de leaderboardpagina refresht automatisch elke 15 seconden
- als een pagina al open stond na een codewijziging: doe een harde refresh
- de seasonpagina hoort nu `status = active` te tonen voor de dev season
