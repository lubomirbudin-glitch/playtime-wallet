# Zkouška aktualizace úloh v dočasné složce.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$koren = Split-Path $PSScriptRoot
. "$koren\ulohy-aktualizace.ps1"
$t = Join-Path $env:TEMP ('ulohy-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $t | Out-Null
$chyb = 0
function Test-Vec($co, $ok) { if ($ok) { "ok      $co" } else { $script:chyb++; "SELHAL  $co" } }
function Get-Otisk($f) { (Get-FileHash $f).Hash }
# starší vydaná verze, úprava rodiče a chybějící soubor. Starší verze je vymyšlená, veřejné repo nemá historii.
$zdroj = "$t-zdroj"; Copy-Item "$koren\ulohy" $zdroj -Recurse
[IO.File]::WriteAllText("$t\6-pocitace.txt", "# název: Počítače`r`nStará otázka?;ano`r`n")
[IO.File]::AppendAllText("$zdroj\otisky.sha", (Get-Otisk "$t\6-pocitace.txt") + " ulohy/6-pocitace.txt`n")
[IO.File]::WriteAllText("$t\5-logika.txt", [IO.File]::ReadAllText("$koren\ulohy\5-logika.txt") + "Moje otázka?;ano`r`n")
$moje = Get-Otisk "$t\5-logika.txt"
Test-Vec 'výchozí stav je opravdu starší verze' ((Get-Otisk "$t\6-pocitace.txt") -ne (Get-Otisk "$koren\ulohy\6-pocitace.txt"))
Update-Ulohy $zdroj $t 6>$null
Test-Vec 'neupravená starší verze se obnoví' ((Get-Otisk "$t\6-pocitace.txt") -eq (Get-Otisk "$koren\ulohy\6-pocitace.txt"))
Test-Vec 'úprava rodiče zůstane' ((Get-Otisk "$t\5-logika.txt") -eq $moje)
Test-Vec 'a nová verze je vedle' (Test-Path "$t\5-logika.txt.nova")
Test-Vec 'chybějící úlohy se doplní' (Test-Path "$t\7-vesmir.txt")
Remove-Item $t, $zdroj -Recurse
"selhalo: $chyb"
exit $chyb
