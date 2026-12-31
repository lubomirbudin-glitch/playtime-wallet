# Zkontroluje výuku, případně i záznam průchodu: tools\kontrola.ps1 zvirata.txt [zaznam-zvirata.txt]
# Bez parametrů zkontroluje celé repo. S třetím parametrem udělá ze záznamu veřejný souhrn:
# tools\kontrola.ps1 vyuky\zvirata\vyuka.txt D:\soukrome\zaznam-zvirata.txt vyuky\zvirata\souhrn-1.txt
param([string]$Vyuka, [string]$Zaznam, [string]$Souhrn)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$koren = Split-Path $PSScriptRoot
New-Item -ItemType Directory -Force "$koren\build" | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$soubory = @([IO.File]::ReadAllLines("$koren\zdroje.txt") | Where-Object { $_ -and $_[0] -ne '#' } | ForEach-Object { Join-Path $koren $_ }) + "$PSScriptRoot\Kontrola.cs"
& $csc /nologo /utf8output /codepage:65001 /target:exe /main:KontrolaVyuky "/out:$koren\build\Kontrola.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $soubory
if ($LASTEXITCODE -ne 0) { exit 2 }
[string[]]$co = if ($Vyuka) { @((Resolve-Path $Vyuka).Path) } else { @('--repo', $koren) }
if ($Zaznam) { $co += (Resolve-Path $Zaznam).Path }
if ($Souhrn) { $co += $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Souhrn) }
& "$koren\build\Kontrola.exe" $co
exit $LASTEXITCODE
