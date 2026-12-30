# Instalace časové peněženky. Spouští se přes INSTALOVAT.bat z účtu rodiče.
$ErrorActionPreference = 'Stop'
$zdroj = $PSScriptRoot
$cil = Join-Path $env:ProgramFiles 'Penezenka'
$stara = Join-Path $env:ProgramData 'Penezenka' # sem ukládala první verze
$uloha = 'Casova penezenka'
$hlidac = 'Casova penezenka hlidac'

try {
    $csc = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe", "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $csc) { throw 'Ve Windows chybí .NET Framework 4.' }

    $ucty = @(Get-LocalUser | Where-Object { $_.Enabled })
    Write-Host "`nÚčty na tomto počítači:"
    for ($i = 0; $i -lt $ucty.Count; $i++) { Write-Host "  $($i + 1)) $($ucty[$i].Name)  $($ucty[$i].FullName)" }
    $volba = 0
    if (-not [int]::TryParse((Read-Host 'Číslo účtu dítěte'), [ref]$volba) -or $volba -lt 1 -or $volba -gt $ucty.Count) { throw 'Takový účet v seznamu není.' }
    $dite = $ucty[$volba - 1]

    $spravci = @(Get-CimInstance Win32_GroupUser | Where-Object {
        $_.GroupComponent.Name -eq (Get-LocalGroup -SID 'S-1-5-32-544').Name } | ForEach-Object { $_.PartComponent.Name })
    if ($spravci -contains $dite.Name) {
        throw "Účet $($dite.Name) je správce počítače a program by šel snadno vypnout. V Nastavení > Účty > Jiní uživatelé ho změň na standardní, nebo dítěti založ nový účet."
    }

    $pinSoubor = Join-Path $cil 'pin.txt'
    $pin = $null
    if (-not (Test-Path $pinSoubor) -or (Read-Host 'PIN už existuje. Změnit? (a/n)') -eq 'a') {
        $pin = Read-Host 'Nový PIN rodiče (aspoň 4 znaky)'
        if ($pin.Length -lt 4) { throw 'PIN je moc krátký.' }
    }

    Get-ScheduledTask -TaskName $hlidac, $uloha -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false
    Get-Process -Name 'Penezenka' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 1

    New-Item -ItemType Directory -Force -Path $cil, (Join-Path $cil 'ulohy') | Out-Null
    # Vlastní nastavení a upravené úlohy z minulé instalace se nepřepisují.
    if (-not (Test-Path "$cil\nastaveni.ini")) { Copy-Item "$zdroj\nastaveni.ini" $cil }
    Copy-Item "$zdroj\zaklad.ini" $cil -Force # základní seznam se naopak vždy obnoví
    . "$zdroj\ulohy-aktualizace.ps1"
    Update-Ulohy "$zdroj\ulohy" "$cil\ulohy"
    # Průvodce: texty a obrázky se vždy obnoví.
    New-Item -ItemType Directory -Force -Path "$cil\pruvodce\obrazky" | Out-Null
    Copy-Item "$zdroj\pruvodce\texty.txt" "$cil\pruvodce" -Force
    Copy-Item "$zdroj\pruvodce\obrazky\*.png" "$cil\pruvodce\obrazky" -Force

    $soubory = @([IO.File]::ReadAllLines("$zdroj\zdroje.txt") | Where-Object { $_ -and $_[0] -ne '#' } | ForEach-Object { Join-Path $zdroj $_ })
    & $csc /nologo /codepage:65001 /target:winexe "/out:$cil\Penezenka.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $soubory
    if ($LASTEXITCODE -ne 0) { throw 'Program se nepodařilo sestavit.' }

    if ($pin) {
        $sul = New-Object byte[] 16
        $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); $rng.GetBytes($sul)
        $k = New-Object Security.Cryptography.Rfc2898DeriveBytes($pin, $sul, 100000)
        [IO.File]::WriteAllText($pinSoubor, [Convert]::ToBase64String($sul) + ':' + [Convert]::ToBase64String($k.GetBytes(32)))
    }

    # Otisk PINu smí číst jen systém a správci. Stav leží v Program Files, dítě ho může jen číst.
    & icacls $pinSoubor /inheritance:r /grant:r '*S-1-5-18:F' '*S-1-5-32-544:F' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Nepodařilo se nastavit práva k PINu.' }

    # Zůstatek z první verze se převezme, stará složka zmizí.
    if (Test-Path $stara) {
        if ((Test-Path "$stara\stav.txt") -and -not (Test-Path "$cil\stav.txt")) {
            [IO.File]::WriteAllText("$cil\stav.txt", [IO.File]::ReadAllText("$stara\stav.txt"))
        }
        Remove-Item $stara -Recurse -Force
    }

    # Hlídač běží pod systémovým účtem od startu počítače a drží peněženku.
    $jakHlidac = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit ([TimeSpan]::Zero)
    $kdyHlidac = @((New-ScheduledTaskTrigger -AtStartup),
                   (New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 1)))
    Register-ScheduledTask -TaskName $hlidac -Trigger $kdyHlidac -Settings $jakHlidac `
        -Action (New-ScheduledTaskAction -Execute "$cil\Penezenka.exe" -Argument "--hlidac `"$($dite.Name)`"") `
        -Principal (New-ScheduledTaskPrincipal -UserId 'S-1-5-18' -LogonType ServiceAccount -RunLevel Highest) | Out-Null
    Start-ScheduledTask -TaskName $hlidac

    # Okno v účtu dítěte: start po přihlášení, každou minutu kontrola. Mezitím ho hlídač spouští sám.
    $jmeno = "$env:COMPUTERNAME\$($dite.Name)"
    $akce = New-ScheduledTaskAction -Execute "$cil\Penezenka.exe"
    $kdy = @((New-ScheduledTaskTrigger -AtLogOn -User $jmeno),
             (New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 1)))
    $kdo = New-ScheduledTaskPrincipal -UserId $jmeno -LogonType Interactive -RunLevel Limited
    $jak = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit ([TimeSpan]::Zero)
    Register-ScheduledTask -TaskName $uloha -Action $akce -Trigger $kdy -Principal $kdo -Settings $jak | Out-Null

    Write-Host "`nHotovo. Přihlas se do účtu $($dite.Name), do minuty se vpravo dole objeví peněženka." -ForegroundColor Green
    Write-Host "Kurzy a pravidla: $cil\nastaveni.ini"
    Write-Host "Úlohy: $cil\ulohy"
}
catch { Write-Host "`nNepovedlo se: $($_.Exception.Message)" -ForegroundColor Red }
Read-Host "`nZavři klávesou Enter"
