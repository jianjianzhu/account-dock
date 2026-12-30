param([switch]$Install)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force $out | Out-Null
foreach ($target in 'AccountDock','Bridge') {
    $options = if ($target -eq 'AccountDock') { '/target:winexe','/main:Lite' } else { '/target:exe','/main:Bridge' }
    & $csc /nologo /platform:x64 /codepage:65001 /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Xml.Linq.dll @options "/out:$out\$target.exe" Dock.cs Bridge.cs Sites.cs
    if ($LASTEXITCODE) { throw "Build failed: $target" }
}
$test = Start-Process "$out\AccountDock.exe" -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
if ($test.ExitCode) { throw "Self-test failed: $($test.ExitCode)" }
if (!$Install) { return }
$dest = "$env:LOCALAPPDATA\Programs\AccountDock"
$key = 'HKCU:\Software\Google\Chrome\NativeMessagingHosts\local.accountdock.launcher'
if ((Test-Path $dest) -or (Test-Path $key)) { throw 'Existing installation detected. No files replaced.' }
New-Item -ItemType Directory "$dest\Extension" -Force | Out-Null
Copy-Item "$out\AccountDock.exe","$out\Bridge.exe" $dest
foreach ($name in 'manifest.json','popup.html','style.css','popup.js') {
    Copy-Item "Extension\$name" "$dest\Extension"
}
Copy-Item README.md (Join-Path $dest (([string][char]0x8bf4)+[char]0x660e+'.txt'))
$hostConfig = @{
    name='local.accountdock.launcher'
    description='Account Dock'
    path="$dest\Bridge.exe"
    type='stdio'
    allowed_origins=@('chrome-extension://jmpbndkfeomeppgnaaibiblkeponmfek/')
}
[IO.File]::WriteAllText("$dest\host.json",($hostConfig | ConvertTo-Json),[Text.UTF8Encoding]::new($false))
New-Item -Path $key -Value "$dest\host.json" -Force | Out-Null
Write-Output "Launch $dest\AccountDock.exe and load $dest\Extension in Chrome."
