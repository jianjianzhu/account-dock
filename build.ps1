param([switch]$Install,[switch]$Upgrade,[switch]$Package)
$ErrorActionPreference = 'Stop'
if ($Install -and $Upgrade) { throw 'Choose -Install or -Upgrade.' }
$prebuilt = !(Test-Path "$PSScriptRoot\AccountDock.csproj")
$out = "$PSScriptRoot\app"
if (!$prebuilt) {
    $version = ([xml](Get-Content -Raw "$PSScriptRoot\Directory.Build.props")).Project.PropertyGroup.Version
    if ($version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw 'Expected a numeric major.minor.patch version.' }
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
    $manifest = Get-Content -Raw -Encoding UTF8 "$out\Extension\manifest.json" | ConvertFrom-Json
    $manifest.version = $version
    [IO.File]::WriteAllText("$out\Extension\manifest.json", ($manifest | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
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
    $zip = "$PSScriptRoot\build\AccountDock-$version-win-x64.zip"
    Compress-Archive -Path "$base\*" -DestinationPath $zip -Force
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$zip.sha256", "$hash  $([IO.Path]::GetFileName($zip))`n", [Text.Encoding]::ASCII)
    Write-Output "$hash  $zip"
}
if (!$Install -and !$Upgrade) { return }
. "$PSScriptRoot\Deploy.ps1"
Install-AccountDock -Source $out -Destination "$env:LOCALAPPDATA\Programs\AccountDock" -Updating:$Upgrade -Register
