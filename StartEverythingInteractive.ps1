$ErrorActionPreference = "Stop"

$root = "C:\app\marvel\MHServerEmu"
$runtimePath = Join-Path $root "src\MHServerEmu\bin\x64\Release\net8.0"
$startServerBat = Join-Path $runtimePath "StartServer.bat"
$stopServerBat = Join-Path $runtimePath "StopServer.bat"
$apiPath = Join-Path $root "src\SeasonPlatform.Api"
$webPath = Join-Path $root "src\SeasonPlatform.Web"
$apiOut = Join-Path $apiPath "season-platform-api.out.log"
$apiErr = Join-Path $apiPath "season-platform-api.err.log"
$webOut = Join-Path $webPath "season-platform-web.out.log"
$webErr = Join-Path $webPath "season-platform-web.err.log"

function Stop-PortProcess {
    param(
        [int]$Port
    )

    $connections = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue
    foreach ($connection in $connections) {
        if ($connection.OwningProcess -gt 0) {
            Stop-Process -Id $connection.OwningProcess -Force -ErrorAction SilentlyContinue
        }
    }
}

function Wait-HttpReady {
    param(
        [string]$Url,
        [int]$Attempts = 60
    )

    for ($i = 0; $i -lt $Attempts; $i++) {
        try {
            $response = Invoke-WebRequest -UseBasicParsing $Url -TimeoutSec 3
            if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 500) {
                return $true
            }
        }
        catch {
        }

        Start-Sleep -Seconds 1
    }

    return $false
}

$apiProcess = $null
$webProcess = $null

try {
    Write-Host "Oude processen stoppen..."
    if (Test-Path $stopServerBat) {
        cmd /c $stopServerBat | Out-Null
    }

    Stop-PortProcess -Port 5000
    Stop-PortProcess -Port 5001
    Start-Sleep -Seconds 1

    Write-Host "Season platform builden..."
    dotnet build (Join-Path $root "MHServerEmu.sln") -c Debug | Out-Null

    foreach ($logFile in @($apiOut, $apiErr, $webOut, $webErr)) {
        if (Test-Path $logFile) {
            Remove-Item $logFile -Force
        }
    }

    Write-Host "Gameserver starten..."
    Start-Process "cmd.exe" -ArgumentList "/c `"$startServerBat`"" -WorkingDirectory $runtimePath | Out-Null

    Write-Host "Publieke API starten..."
    $apiProcess = Start-Process dotnet `
        -ArgumentList "run --no-launch-profile --urls http://127.0.0.1:5000" `
        -WorkingDirectory $apiPath `
        -PassThru `
        -RedirectStandardOutput $apiOut `
        -RedirectStandardError $apiErr

    Write-Host "Publieke website starten..."
    $webProcess = Start-Process dotnet `
        -ArgumentList "run --no-launch-profile --urls http://127.0.0.1:5001" `
        -WorkingDirectory $webPath `
        -PassThru `
        -RedirectStandardOutput $webOut `
        -RedirectStandardError $webErr

    if (-not (Wait-HttpReady -Url "http://127.0.0.1:5000/health")) {
        throw "Public API start niet correct."
    }

    if (-not (Wait-HttpReady -Url "http://127.0.0.1:5001/health")) {
        throw "Public website start niet correct."
    }

    Write-Host ""
    Write-Host "Alles draait."
    Write-Host "Game dashboard: http://localhost:8080/Dashboard/ (kan nog even nodig hebben)"
    Write-Host "Website:        http://127.0.0.1:5001/"
    Write-Host "API:            http://127.0.0.1:5000/"
    Write-Host ""
    Write-Host "Druk op Ctrl+C om alles te stoppen."
    Write-Host ""

    Start-Process "http://127.0.0.1:5001/"

    while ($true) {
        Start-Sleep -Seconds 1
    }
}
finally {
    Write-Host ""
    Write-Host "Alles stoppen..."

    if ($webProcess -and -not $webProcess.HasExited) {
        Stop-Process -Id $webProcess.Id -Force -ErrorAction SilentlyContinue
    }

    if ($apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
    }

    Stop-PortProcess -Port 5000
    Stop-PortProcess -Port 5001

    if (Test-Path $stopServerBat) {
        cmd /c $stopServerBat | Out-Null
    }
}
