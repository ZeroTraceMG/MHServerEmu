param(
    [switch]$Force
)

$ErrorActionPreference = "Stop"

$root = "C:\app\marvel\MHServerEmu"
$runtimePath = Join-Path $root "src\MHServerEmu\bin\x64\Release\net8.0"
$accountDbPath = Join-Path $runtimePath "Data\Account.db"
$leaderboardsDir = Join-Path $runtimePath "Data\Leaderboards"
$leaderboardsDbPath = Join-Path $leaderboardsDir "Leaderboards.db"
$sqliteAssemblyPath = Join-Path $root "dep\System.Data.SQLite\System.Data.SQLite.dll"

if ((Test-Path $accountDbPath) -eq $false) {
    throw "Account.db niet gevonden: $accountDbPath"
}

if ((Test-Path $sqliteAssemblyPath) -eq $false) {
    throw "System.Data.SQLite.dll niet gevonden: $sqliteAssemblyPath"
}

[System.IO.Directory]::SetCurrentDirectory($runtimePath)
$env:PATH = "$runtimePath;$env:PATH"

if ((Test-Path $leaderboardsDbPath) -and -not $Force) {
    throw "Leaderboards.db bestaat al. Gebruik -Force om opnieuw op te bouwen."
}

if (Test-Path $leaderboardsDbPath) {
    Remove-Item $leaderboardsDbPath -Force
}

if ((Test-Path $leaderboardsDir) -eq $false) {
    New-Item -ItemType Directory -Path $leaderboardsDir | Out-Null
}

Add-Type -Path $sqliteAssemblyPath

$schema = @"
PRAGMA user_version = 1;

CREATE TABLE "Leaderboards" (
    "LeaderboardId" INTEGER NOT NULL PRIMARY KEY,
    "PrototypeName" TEXT,
    "ActiveInstanceId" INTEGER,
    "IsEnabled" INTEGER,
    "StartTime" INTEGER,
    "MaxResetCount" INTEGER
);

CREATE TABLE "Instances" (
    "InstanceId" INTEGER NOT NULL PRIMARY KEY,
    "LeaderboardId" INTEGER NOT NULL,
    "State" INTEGER,
    "ActivationDate" INTEGER,
    "Visible" INTEGER,
    FOREIGN KEY("LeaderboardId") REFERENCES "Leaderboards"("LeaderboardId") ON DELETE CASCADE
);

CREATE TABLE "Entries" (
    "InstanceId" INTEGER NOT NULL,
    "ParticipantId" INTEGER NOT NULL,
    "Score" INTEGER,
    "HighScore" INTEGER,
    "RuleStates" BLOB,
    PRIMARY KEY ("InstanceId", "ParticipantId"),
    FOREIGN KEY("InstanceId") REFERENCES "Instances"("InstanceId") ON DELETE CASCADE
);

CREATE TABLE "MetaEntries" (
    "LeaderboardId" INTEGER NOT NULL,
    "InstanceId" INTEGER NOT NULL,
    "SubLeaderboardId" INTEGER NOT NULL,
    "SubInstanceId" INTEGER NOT NULL,
    PRIMARY KEY("LeaderboardId", "InstanceId", "SubLeaderboardId"),
    FOREIGN KEY("LeaderboardId") REFERENCES "Leaderboards"("LeaderboardId") ON DELETE CASCADE
);

CREATE TABLE "Rewards" (
    "LeaderboardId" INTEGER NOT NULL,
    "InstanceId" INTEGER NOT NULL,
    "ParticipantId" INTEGER NOT NULL,
    "Rank" INTEGER NOT NULL,
    "RewardId" INTEGER NOT NULL,
    "CreationDate" INTEGER,
    "RewardedDate" INTEGER,
    PRIMARY KEY ("LeaderboardId", "InstanceId", "ParticipantId"),
    FOREIGN KEY("InstanceId") REFERENCES "Instances"("InstanceId") ON DELETE CASCADE
);

CREATE INDEX idx_instances_leaderboardid ON Instances (LeaderboardId);
CREATE INDEX idx_entries_instanceid ON Entries (InstanceId);
CREATE INDEX idx_rewards_participantid ON Rewards (ParticipantId);
"@

$accountConnection = New-Object System.Data.SQLite.SQLiteConnection("Data Source=$accountDbPath;Version=3;")
$leaderboardConnection = New-Object System.Data.SQLite.SQLiteConnection("Data Source=$leaderboardsDbPath;Version=3;")

try {
    $accountConnection.Open()
    $leaderboardConnection.Open()

    $schemaCommand = $leaderboardConnection.CreateCommand()
    $schemaCommand.CommandText = $schema
    [void]$schemaCommand.ExecuteNonQuery()

    $accounts = New-Object System.Data.DataTable
    $accountCommand = $accountConnection.CreateCommand()
    $accountCommand.CommandText = "SELECT Id, PlayerName FROM Account ORDER BY PlayerName ASC;"
    $adapter = New-Object System.Data.SQLite.SQLiteDataAdapter($accountCommand)
    [void]$adapter.Fill($accounts)

    if ($accounts.Rows.Count -eq 0) {
        throw "Geen accounts gevonden in Account.db."
    }

    $nowUnix = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()

    $leaderboardInsert = $leaderboardConnection.CreateCommand()
    $leaderboardInsert.CommandText = "INSERT INTO Leaderboards (LeaderboardId, PrototypeName, ActiveInstanceId, IsEnabled, StartTime, MaxResetCount) VALUES (1, 'DevSeasonScore', 1, 1, @startTime, 0);"
    [void]$leaderboardInsert.Parameters.AddWithValue("@startTime", $nowUnix)
    [void]$leaderboardInsert.ExecuteNonQuery()

    $instanceInsert = $leaderboardConnection.CreateCommand()
    $instanceInsert.CommandText = "INSERT INTO Instances (InstanceId, LeaderboardId, State, ActivationDate, Visible) VALUES (1, 1, 1, @activationDate, 1);"
    [void]$instanceInsert.Parameters.AddWithValue("@activationDate", $nowUnix)
    [void]$instanceInsert.ExecuteNonQuery()

    $rank = 0
    foreach ($row in $accounts.Rows) {
        $rank++
        $score = [int64](100000 - ($rank * 2500))
        $highScore = $score + 500
        $participantId = [int64]$row["Id"]

        $entryInsert = $leaderboardConnection.CreateCommand()
        $entryInsert.CommandText = "INSERT INTO Entries (InstanceId, ParticipantId, Score, HighScore, RuleStates) VALUES (1, @participantId, @score, @highScore, @ruleStates);"
        [void]$entryInsert.Parameters.AddWithValue("@participantId", $participantId)
        [void]$entryInsert.Parameters.AddWithValue("@score", $score)
        [void]$entryInsert.Parameters.AddWithValue("@highScore", $highScore)
        [void]$entryInsert.Parameters.AddWithValue("@ruleStates", [byte[]](0,0,0,0))
        [void]$entryInsert.ExecuteNonQuery()
    }

    Write-Host "Dev leaderboard seed klaar."
    Write-Host "Database: $leaderboardsDbPath"
    Write-Host "Entries:  $($accounts.Rows.Count)"
}
finally {
    if ($accountConnection.State -eq [System.Data.ConnectionState]::Open) {
        $accountConnection.Close()
    }

    if ($leaderboardConnection.State -eq [System.Data.ConnectionState]::Open) {
        $leaderboardConnection.Close()
    }
}
