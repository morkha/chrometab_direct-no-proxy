$ErrorActionPreference = 'Stop'
try {
    $base = Join-Path $env:LOCALAPPDATA 'DirectTabChrome'
    $hostDir = Join-Path $base 'Host'
    $extensionDir = Join-Path $base 'Extension'
    $hostExe = Join-Path $hostDir 'DirectTabHost.exe'
    $hostManifest = Join-Path $hostDir 'ir.directtab.chrome.json'
    $source = Join-Path $PSScriptRoot 'native\DirectTabHost.cs'
    $extensionID = (Get-Content (Join-Path $PSScriptRoot 'native\extension-id.txt') -Raw).Trim()
    if ($extensionID -notmatch '^[a-p]{32}$') { throw 'Invalid extension ID.' }
    $compilers = @(
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
    )
    $csc = $compilers | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $csc) { throw 'Windows .NET Framework 4.x C# compiler not found.' }
    New-Item -ItemType Directory -Force -Path $hostDir,$extensionDir | Out-Null
    $tempExe = Join-Path $hostDir ('build-' + [Guid]::NewGuid().ToString('N') + '.exe')
    & $csc /nologo /target:exe /optimize+ /reference:System.Web.Extensions.dll ('/out:' + $tempExe) $source
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $tempExe)) { throw 'Native helper build failed.' }
    Move-Item -Force -LiteralPath $tempExe -Destination $hostExe
    Copy-Item -Path (Join-Path $PSScriptRoot 'extension\*') -Destination $extensionDir -Recurse -Force
    $manifest = @{
        name = 'ir.directtab.chrome'
        description = 'Direct Tab Chrome native companion'
        path = $hostExe
        type = 'stdio'
        allowed_origins = @("chrome-extension://$extensionID/")
    } | ConvertTo-Json -Compress
    [IO.File]::WriteAllText($hostManifest, $manifest, (New-Object System.Text.UTF8Encoding($false)))
    $regKey = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Software\Google\Chrome\NativeMessagingHosts\ir.directtab.chrome')
    try { $regKey.SetValue('', $hostManifest, [Microsoft.Win32.RegistryValueKind]::String) } finally { $regKey.Dispose() }
    Write-Host 'Installation successful.' -ForegroundColor Green
    Write-Host ''
    Write-Host '1. In Chrome, open chrome://extensions/'
    Write-Host '2. Enable Developer mode, then click Load unpacked.'
    Write-Host '3. Select this exact folder:'
    Write-Host $extensionDir -ForegroundColor Cyan
    Write-Host "4. Expected extension ID: $extensionID"
    Write-Host '5. Pin Direct Tab in the Chrome toolbar and click it on a web page.'
    exit 0
} catch {
    Write-Host ('Installation failed: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
