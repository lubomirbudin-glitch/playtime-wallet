# Obnoví úlohy, které rodič neměnil. Pozná je podle otisků všech vydaných verzí v ulohy\otisky.sha.
# Upravený soubor nechá být a novou verzi položí vedle něj jako <název>.nova.
function Update-Ulohy([string]$Odkud, [string]$Kam) {
    $zname = @{}
    [IO.File]::ReadAllLines("$Odkud\otisky.sha") | ForEach-Object { $zname[($_ -split ' ')[0]] = $true }
    foreach ($f in Get-ChildItem "$Odkud\*.txt") {
        $c = Join-Path $Kam $f.Name
        $nova = "$c.nova"
        if (Test-Path $c) {
            $h = (Get-FileHash $c -Algorithm SHA256).Hash
            if ($h -eq (Get-FileHash $f.FullName -Algorithm SHA256).Hash) { if (Test-Path $nova) { Remove-Item $nova }; continue }
            if (-not $zname[$h]) {
                Copy-Item $f.FullName $nova -Force
                Write-Host "Úlohy $($f.Name) sis upravil, nechávám je. Nová verze je vedle jako $($f.Name).nova."
                continue
            }
        }
        Copy-Item $f.FullName $c -Force
    }
}
