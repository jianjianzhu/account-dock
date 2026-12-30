param([switch]$Install,[switch]$Upgrade,[switch]$Package)
$ErrorActionPreference = 'Stop'
if ($Install -and $Upgrade) { throw 'Choose -Install or -Upgrade.' }
$prebuilt = !(Test-Path "$PSScriptRoot\AccountDock.csproj")
$out = "$PSScriptRoot\app"
if (!$prebuilt) {
    $out = "$PSScriptRoot\build\$([guid]::NewGuid().ToString('N'))\app"
    dotnet restore "$PSScriptRoot\Vault\Vault.csproj" --locked-mode
    if ($LASTEXITCODE) { throw 'Vault restore failed' }
    foreach ($project in 'AccountDock.csproj','Native\Bridge.csproj','Vault\Vault.csproj') {
        $target = $out
        $extra = @()
        if ($project -like 'Vault*') { $target = "$out\Vault"; $extra = @('--no-restore') }
        dotnet publish "$PSScriptRoot\$project" -c Release -o $target -p:DebugType=None @extra
        if ($LASTEXITCODE) { throw "Build failed for $project" }
    }
    New-Item -ItemType Directory "$out\Extension" | Out-Null
    foreach ($name in 'manifest.json','popup.html','style.css','popup.js','icon16.png','icon32.png','icon48.png','icon128.png') {
        Copy-Item "$PSScriptRoot\Extension\$name" "$out\Extension"
    }
}
foreach ($app in 'AccountDock.exe','Vault\AccountVault.exe') {
    $test = Start-Process "$out\$app" -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
    if ($test.ExitCode) { throw "$app test failed ($($test.ExitCode))" }
}
Write-Output "Tests passed: $out"
if ($Package) {
    if ($prebuilt) { throw 'Package from a source tree.' }
    $base = Split-Path $out
    foreach ($name in 'build.ps1','Deploy.ps1','README.md','LICENSE') { Copy-Item "$PSScriptRoot\$name" $base }
    New-Item -ItemType Directory "$base\docs" | Out-Null
    Copy-Item "$PSScriptRoot\docs\dashboard.png" "$base\docs"
    $license = Join-Path ((dotnet nuget locals global-packages --list) -replace '^.*?:\s+','') 'otp.net\1.4.1\LICENSE.txt'
    Copy-Item $license "$base\Otp.NET-LICENSE.txt"
    $zip = "$PSScriptRoot\build\AccountDock-2.1.1-win-x64.zip"
    Compress-Archive -Path "$base\*" -DestinationPath $zip -Force
    Get-FileHash $zip
}
if (!$Install -and !$Upgrade) { return }
. "$PSScriptRoot\Deploy.ps1"
Install-AccountDock -Source $out -Destination "$env:LOCALAPPDATA\Programs\AccountDock" -Updating:$Upgrade -Register
