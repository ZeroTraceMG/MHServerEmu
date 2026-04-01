$ErrorActionPreference = "Stop"

$root = "C:\app\marvel\MHServerEmu"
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
        [int]$Attempts = 30
    )

    for ($i = 0; $i -lt $Attempts; $i++) {
        try {
            $response = Invoke-WebRequest -UseBasicParsing $Url -TimeoutSec 3
            if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 500) {
                return
            }
        }
        catch {
        }

        Start-Sleep -Seconds 1
    }

    throw "Service niet bereikbaar: $Url"
}

Write-Host "Oude listeners op 5000 en 5001 stoppen..."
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

Write-Host "SeasonPlatform.Api starten op http://127.0.0.1:5000 ..."
Start-Process dotnet `
    -ArgumentList "run --no-launch-profile --urls http://127.0.0.1:5000" `
    -WorkingDirectory $apiPath `
    -RedirectStandardOutput $apiOut `
    -RedirectStandardError $apiErr | Out-Null

Write-Host "SeasonPlatform.Web starten op http://127.0.0.1:5001 ..."
Start-Process dotnet `
    -ArgumentList "run --no-launch-profile --urls http://127.0.0.1:5001" `
    -WorkingDirectory $webPath `
    -RedirectStandardOutput $webOut `
    -RedirectStandardError $webErr | Out-Null

Write-Host "Wachten tot API en Web reageren..."
Wait-HttpReady -Url "http://127.0.0.1:5000/health"
Wait-HttpReady -Url "http://127.0.0.1:5001/health"

Write-Host ""
Write-Host "Season Platform draait."
Write-Host "API:  http://127.0.0.1:5000"
Write-Host "WEB:  http://127.0.0.1:5001"
Write-Host ""
Write-Host "Logs:"
Write-Host "  $apiOut"
Write-Host "  $webOut"
Write-Host ""

Start-Process "http://127.0.0.1:5001/"
