# Zkouška se skutečnými procesy: hlídač + okno mimo obrazovku, bez kurzů, takže nic nezavírá ani neminimalizuje.
# Nic neinstaluje. Spouštět bez práv správce, stejně jako je nemá dítě.
param([string]$Zdroj = (Join-Path (Split-Path $PSScriptRoot) 'Penezenka.cs'), [string]$Jmeno = 'zkouska')
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$z = Join-Path (Split-Path $PSScriptRoot) "build\$Jmeno"
if (Test-Path $z) { Remove-Item $z -Recurse -Force }
New-Item -ItemType Directory -Force "$z\ulohy" | Out-Null
$exe = "$z\Penezenka-$Jmeno.exe"
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$koren = Split-Path $PSScriptRoot
$soubory = @([IO.File]::ReadAllLines("$koren\zdroje.txt") | Where-Object { $_ -and $_[0] -ne '#' } | ForEach-Object { if ($_ -eq 'Penezenka.cs') { $Zdroj } else { Join-Path $koren $_ } })
& $csc /nologo /utf8output /codepage:65001 /define:ZKOUSKA /target:winexe "/out:$exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $soubory
if ($LASTEXITCODE -ne 0) { exit 1 }
[IO.File]::WriteAllText("$z\nastaveni.ini", "[pravidla]`nzaklad_denne = 30`nneznamy_program = 0`nneznamy_web = 0`nvideo_v_okenku = 0`npruvodce_hlas = 0`n")
Add-Type 'using System; using System.Runtime.InteropServices; public static class Uklid { [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l); }'

Copy-Item "$koren\pruvodce" $z -Recurse

$script:chyb = 0
function Test-Vec($co, $ok) { if ($ok) { "ok      $co" } else { $script:chyb++; "SELHAL  $co" } }
function Read-Stav { try { [IO.File]::ReadAllText("$z\stav.txt") } catch { '' } }
function Wait-Stav($vzor) { for ($i = 0; $i -lt 50; $i++) { if ((Read-Stav) -match $vzor) { return $true }; Start-Sleep -Milliseconds 200 }; $false }
function Wait-Pruvodce { for ($i = 0; $i -lt 40; $i++) { try { if ([IO.File]::ReadAllText("$z\pruvodce.txt") -match 'poprve') { return $true } } catch { }; Start-Sleep -Milliseconds 200 }; $false }
function Start-Hlidac { $p = Start-Process $exe '--hlidac' -PassThru; $null = $p.Handle; $env:ZKOUSKA_HLIDAC = $p.Id; $p }

$okno = $null
$hlidac = Start-Hlidac
try {
    $okno = Start-Process $exe -PassThru
    $null = $okno.Handle
    Test-Vec 'hlídač dostává hlášení od okna' (Wait-Stav '(?m)^@')
    Test-Vec 'okno běží' (-not $okno.HasExited)
    Test-Vec 'průvodce uvítal' (Wait-Pruvodce)

    # Cizí program (tady PowerShell) zkusí hlídači nadiktovat lekci.
    $odpoved = $null
    $r = New-Object IO.Pipes.NamedPipeClientStream('.', "Zkouska-$Jmeno", [IO.Pipes.PipeDirection]::InOut)
    try {
        $r.Connect(2000)
        $w = New-Object IO.StreamWriter($r); $w.WriteLine("LEKCE`tLogika`t10"); $w.Flush()
        $odpoved = (New-Object IO.StreamReader($r)).ReadLine()
    } catch [IO.IOException] { } finally { $r.Dispose() }
    Start-Sleep 2
    Test-Vec 'cizí program odpověď nedostane' (-not $odpoved)
    Test-Vec 'cizí program minuty nepřipíše' (Wait-Stav '(?m)^zustatek=30\r?$')

    $druhe = Start-Process $exe -PassThru
    Test-Vec 'druhé okno se samo zavře' ($druhe.WaitForExit(8000))

    # Výpadek hlídače: okno přežije a po návratu zase hlásí.
    Stop-Process -Id $hlidac.Id -Force; $hlidac.WaitForExit()
    Remove-Item "$z\stav.txt"
    $hlidac = Start-Hlidac
    Test-Vec 'okno se po výpadku hlídače samo připojí' ((Wait-Stav '(?m)^@') -and -not $okno.HasExited)

    $ErrorActionPreference = 'Continue'
    & cmd.exe /c "taskkill /F /PID $($okno.Id) >nul 2>&1"
    Test-Vec 'taskkill okno neukončí' (-not $okno.WaitForExit(1500))
}
finally {
    # Okno se ukončit nedá, proto dostane zprávu WM_QUIT.
    if ($okno -and -not $okno.HasExited) {
        foreach ($t in (Get-Process -Id $okno.Id).Threads) { [void][Uklid]::PostThreadMessage($t.Id, 0x12, [IntPtr]::Zero, [IntPtr]::Zero) }
        if (-not $okno.WaitForExit(5000)) { "Okno zkoušky PID $($okno.Id) zůstalo běžet." }
    }
    Stop-Process -Id $hlidac.Id -Force -ErrorAction SilentlyContinue
}
"selhalo: $script:chyb"
exit $script:chyb
