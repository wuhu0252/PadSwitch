[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $repoRoot '.dotnet-home'
$env:APPDATA = Join-Path $env:DOTNET_CLI_HOME 'AppData'
$env:NUGET_PACKAGES = Join-Path $env:DOTNET_CLI_HOME 'packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'

New-Item -ItemType Directory -Force -Path $env:APPDATA | Out-Null
Push-Location $repoRoot
try {
    # Self-contained publishing needs official Microsoft runtime packs from NuGet.org.
    # The application itself remains completely offline at runtime.
    dotnet restore src\PadSwitch.App\PadSwitch.App.csproj `
        -r win-x64 `
        -p:PublishProfile=Portable `
        --configfile .\NuGet.Publish.Config
    if ($LASTEXITCODE -ne 0) { throw 'Publish restore failed.' }

    dotnet publish src\PadSwitch.App\PadSwitch.App.csproj `
        -p:PublishProfile=Portable `
        --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    Write-Host "Portable executable: $repoRoot\artifacts\publish\PadSwitch.exe"
}
finally {
    Pop-Location
}

