$ErrorActionPreference = "Stop"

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

Stop-PortProcess -Port 5000
Stop-PortProcess -Port 5001

Write-Host "Season Platform gestopt."
