$ErrorActionPreference = 'Stop'
try {
    $reg = 'HKCU:\Software\Google\Chrome\NativeMessagingHosts\ir.directtab.chrome'
    if (Test-Path $reg) { Remove-Item -LiteralPath $reg -Recurse -Force }
    $base = Join-Path $env:LOCALAPPDATA 'DirectTabChrome'
    foreach ($name in @('Host','Extension')) {
        $path = Join-Path $base $name
        if (Test-Path $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    }
    Write-Host 'Helper removed. DirectProfile was preserved.' -ForegroundColor Green
    Write-Host "To manually delete its stored browsing data, delete $base\DirectProfile after closing all direct windows."
    exit 0
} catch {
    Write-Host ('Uninstall failed: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
