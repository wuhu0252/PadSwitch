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
    dotnet restore PadSwitch.sln --configfile .\NuGet.Config
    if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed.' }

    dotnet build PadSwitch.sln -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }

    dotnet run --project tests\PadSwitch.Tests\PadSwitch.Tests.csproj -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw 'PadSwitch tests failed.' }
}
finally {
    Pop-Location
}

