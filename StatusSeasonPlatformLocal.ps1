$ErrorActionPreference = "Stop"

function Show-PortStatus {
    param(
        [string]$Name,
        [int]$Port,
        [string]$Url
    )

    $connection = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1

    if ($null -ne $connection) {
        Write-Host "${Name} process: actief (PID $($connection.OwningProcess))"
    }
    else {
        Write-Host "${Name} process: niet actief"
    }

    try {
        $response = Invoke-WebRequest -UseBasicParsing $Url -TimeoutSec 3
        Write-Host "${Name} health: $($response.StatusCode)"
    }
    catch {
        Write-Host "${Name} health: down"
    }
}

Show-PortStatus -Name "API" -Port 5000 -Url "http://127.0.0.1:5000/health"
Show-PortStatus -Name "Web" -Port 5001 -Url "http://127.0.0.1:5001/health"
