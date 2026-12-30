param([Parameter(Mandatory)][string]$Source)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Deploy.ps1"
$test = Join-Path ([IO.Path]::GetTempPath()) ("DockUpgrade-"+[guid]::NewGuid().ToString("N"))
$dest = Join-Path $test 'AccountDock'
New-Item -ItemType Directory $test | Out-Null
try {
    Install-AccountDock $Source $dest
    New-Item -ItemType Directory "$dest\Data" | Out-Null
    [IO.File]::WriteAllText("$dest\Data\accounts.dat",'synthetic')
    [IO.File]::WriteAllText("$dest\AccountDock.exe",'previous')
    $failed = $false
    $lock = [IO.File]::Open("$dest\Bridge.exe",'Open','Read','None')
    try { Install-AccountDock $Source $dest -Updating } catch { $failed = $true } finally { $lock.Dispose() }
    if (!$failed -or [IO.File]::ReadAllText("$dest\AccountDock.exe") -ne 'previous') { throw 'Rollback failed' }
    Install-AccountDock $Source $dest -Updating
    if ((Get-FileHash "$dest\AccountDock.exe").Hash -ne (Get-FileHash "$Source\AccountDock.exe").Hash) { throw 'Update failed' }
    if ([IO.File]::ReadAllText("$dest\Data\accounts.dat") -ne 'synthetic') { throw 'Data changed' }
    Write-Output 'Rollback and upgrade passed.'
} finally {
    if ((Split-Path $test -Leaf) -match '^DockUpgrade-[0-9a-f]{32}$' -and (Split-Path $test) -eq [IO.Path]::GetTempPath().TrimEnd('\')) {
        Remove-Item -LiteralPath $test -Recurse -Force
    }
}
