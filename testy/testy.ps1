# Přeloží program i testy a spustí je. Nic neinstaluje.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$koren = Split-Path $PSScriptRoot
$build = Join-Path $koren 'build'
New-Item -ItemType Directory -Force $build | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$soubory = @([IO.File]::ReadAllLines("$koren\zdroje.txt") | Where-Object { $_ -and $_[0] -ne '#' } | ForEach-Object { Join-Path $koren $_ }) + @(Get-ChildItem "$PSScriptRoot\*.cs" | ForEach-Object { $_.FullName })
& $csc /nologo /utf8output /codepage:65001 /target:exe /main:Testy "/out:$build\Testy.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $soubory
if ($LASTEXITCODE -ne 0) { exit 1 }
& "$build\Testy.exe"
exit $LASTEXITCODE
