$ErrorActionPreference = 'Stop'
try {
    Get-ScheduledTask -TaskName 'Casova penezenka hlidac', 'Casova penezenka' -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false
    Get-Process -Name 'Penezenka' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 1
    foreach ($s in "$env:ProgramFiles\Penezenka", "$env:ProgramData\Penezenka") { if (Test-Path $s) { Remove-Item $s -Recurse -Force } }
    Write-Host 'Peněženka je odinstalovaná.' -ForegroundColor Green
}
catch { Write-Host "Nepovedlo se: $($_.Exception.Message)" -ForegroundColor Red }
Read-Host 'Zavři klávesou Enter'
