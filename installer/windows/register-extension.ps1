<#
  Copyright 2026 dharillo. Licensed under the LGPL (see COPYING.LESSER).
  Adds or removes the "Favro=extensions/favro/FavroPlasticExtension.dll" line of the
  client's customextensions.conf, keeping every other line, the line endings and the
  absence of a BOM. Run by the MSI; can also be run by hand.
#>
param(
    [Parameter(Mandatory)][ValidateSet('Register', 'Unregister')][string]$Action,
    [Parameter(Mandatory)][string]$ClientDir
)
$ErrorActionPreference = 'Stop'
$log = Join-Path $env:TEMP 'favro-register.log'
try {
# The MSI passes "<folder>\." so that the argument never ends in a backslash (PowerShell would read \" as an escaped quote).
$ClientDir = [IO.Path]::GetFullPath($ClientDir).TrimEnd('\')
$conf = Join-Path $ClientDir 'customextensions.conf'
$entry = 'Favro=extensions/favro/FavroPlasticExtension.dll'
$utf8 = New-Object System.Text.UTF8Encoding($false)

if (-not (Test-Path -LiteralPath $ClientDir -PathType Container)) {
    throw "The Plastic SCM client folder '$ClientDir' does not exist."
}

$text = ''
$eol = "`r`n"
if (Test-Path -LiteralPath $conf) {
    $text = [IO.File]::ReadAllText($conf)
    if ($text -match "(?<!`r)`n") { $eol = "`n" }
}
$lines = @()
if ($text.Length -gt 0) { $lines = @($text -split "\r?\n") }
# Drop trailing empty items produced by the final line break.
while ($lines.Count -gt 0 -and $lines[-1] -eq '') { $lines = $lines[0..($lines.Count - 2)] }
$others = @($lines | Where-Object { $_ -notmatch '^\s*Favro\s*=' })

if ($Action -eq 'Register') {
    if ((Test-Path -LiteralPath $conf) -and -not (Test-Path -LiteralPath "$conf.favro.bak")) {
        Copy-Item -LiteralPath $conf -Destination "$conf.favro.bak"
    }
    $new = @($others) + $entry
} else {
    if (-not (Test-Path -LiteralPath $conf)) { return }
    $new = $others
}

if ($new.Count -eq 0) {
    if (Test-Path -LiteralPath $conf) { Remove-Item -LiteralPath $conf }
} else {
    [IO.File]::WriteAllText($conf, (($new -join $eol) + $eol), $utf8)
}
} catch {
    "$(Get-Date -Format s) $Action '$ClientDir': $($_ | Out-String)" | Add-Content -LiteralPath $log
    exit 1
}
