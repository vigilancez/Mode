$ErrorActionPreference = "Stop"

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

Write-Host "[1/2] Publishing single-file Mode.exe..." -ForegroundColor Cyan
dotnet publish ModeSwitcher.csproj -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -p:UseSharedCompilation=false `
    -o publish\app

Write-Host "[2/2] Building Mode_Setup.exe installer..." -ForegroundColor Cyan
dotnet publish Installer\ModeSetup.csproj -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -p:UseSharedCompilation=false `
    -o dist

Write-Host "Done! Installer ready at: dist\Mode_Setup.exe" -ForegroundColor Green
Get-ChildItem dist\Mode_Setup.exe | Select-Object Name, @{Name="SizeKB";Expression={[math]::Round($_.Length/1KB, 1)}}
