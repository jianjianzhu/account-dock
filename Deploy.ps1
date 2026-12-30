function Install-AccountDock {
    param([string]$Source,[string]$Destination,[switch]$Updating,[switch]$Register)
    $ErrorActionPreference = 'Stop'
    $keys = @('Google\Chrome','Microsoft\Edge','BraveSoftware\Brave-Browser') | ForEach-Object {
        "HKCU:\Software\$_\NativeMessagingHosts\local.accountdock.launcher"
    }
    if ($Updating) {
        if (!(Test-Path "$Destination\AccountDock.exe") -or !(Test-Path "$Destination\Bridge.exe")) { throw 'No installation found. Use -Install.' }
    } elseif (Test-Path $Destination) { throw 'Existing installation detected. Use -Upgrade.' }
    if (Get-Process -Name AccountDock,AccountVault,Bridge -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$Destination\*" }) {
        throw 'Close Account Dock and the vault before updating.'
    }
    $hostPath = "$Destination\host.json"
    $missing = @()
    if ($Register) {
        foreach ($key in $keys) {
            if (!(Test-Path $key)) { $missing += $key }
            elseif ((Get-Item $key).GetValue('') -ne $hostPath -or !$Updating) { throw "Host already registered: $key" }
        }
    }
    $files = @('Vault\Otp.NET.dll')
    foreach ($stem in 'AccountDock','Bridge','Vault\AccountVault') {
        foreach ($suffix in '.exe','.dll','.runtimeconfig.json','.deps.json') { $files += "$stem$suffix" }
    }
    foreach ($name in 'manifest.json','popup.html','style.css','popup.js','icon16.png','icon32.png','icon48.png','icon128.png') {
        $files += "Extension\$name"
    }
    foreach ($file in $files) { if (!(Test-Path "$Source\$file" -PathType Leaf)) { throw "Missing $file" } }
    foreach ($dir in $Destination,"$Destination\Extension","$Destination\Vault") {
        if ((Test-Path $dir) -and ((Get-Item $dir).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Directory link: $dir" }
    }
    $tmp = "$Destination.stage-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory "$tmp\Extension","$tmp\Vault" -Force | Out-Null
    $done = @()
    $created = @()
    try {
        foreach ($file in $files) { Copy-Item -LiteralPath "$Source\$file" "$tmp\$file" }
        $info = ([string][char]0x8bf4)+[char]0x660e+'.txt'
        Copy-Item "$PSScriptRoot\README.md" "$tmp\$info"
        Copy-Item "$PSScriptRoot\LICENSE" $tmp
        $config = @{
            name='local.accountdock.launcher'
            description='Account Dock'
            path="$Destination\Bridge.exe"
            type='stdio'
            allowed_origins=@('chrome-extension://jmpbndkfeomeppgnaaibiblkeponmfek/')
        }
        [IO.File]::WriteAllText("$tmp\host.json",($config | ConvertTo-Json),[Text.UTF8Encoding]::new($false))
        New-Item -ItemType Directory "$Destination\Extension","$Destination\Vault" -Force | Out-Null
        foreach ($file in ($files + @($info,'LICENSE','host.json'))) {
            $target = "$Destination\$file"
            if ([IO.File]::Exists($target)) { [IO.File]::Replace("$tmp\$file",$target,"$tmp\$file.old") }
            else { [IO.File]::Move("$tmp\$file",$target) }
            $done += $file
        }
        foreach ($key in $missing) {
            New-Item -Path $key -Value $hostPath -Force | Out-Null
            $created += $key
        }
    } catch {
        $failure = $_
        foreach ($key in $created) { Remove-Item -LiteralPath $key }
        [array]::Reverse($done)
        foreach ($file in $done) {
            $target = "$Destination\$file"
            if ([IO.File]::Exists("$tmp\$file.old")) { [IO.File]::Replace("$tmp\$file.old",$target,"$tmp\$file.failed") }
            else { [IO.File]::Delete($target) }
        }
        throw $failure
    }
    Remove-Item -LiteralPath $tmp -Recurse -Force
    Write-Output "Launch $Destination\AccountDock.exe and load or reload $Destination\Extension."
}
