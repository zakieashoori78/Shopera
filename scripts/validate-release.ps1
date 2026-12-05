[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Solution = ".\Shopera.sln"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $repoRoot

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$resultsRoot = Join-Path $repoRoot "artifacts\release-validation\$timestamp"
New-Item -ItemType Directory -Force -Path $resultsRoot | Out-Null
$transcriptPath = Join-Path $resultsRoot "validation.log"
Start-Transcript -Path $transcriptPath | Out-Null

function Invoke-Gate {
    param([string]$Name, [scriptblock]$Command)
    Write-Host "`n=== $Name ===" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE."
    }
}

try {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) { throw ".NET SDK is not installed or dotnet is not on PATH." }

    $sdk = dotnet --version
    Write-Host "Using .NET SDK: $sdk"
    if (-not $sdk.StartsWith("10.")) {
        throw "Shopera targets .NET 10. Install/select a .NET 10 SDK."
    }

    $docker = Get-Command docker -ErrorAction SilentlyContinue
    if (-not $docker) { throw "Docker CLI is required by SQL Server Testcontainers integration tests and the image build." }
    Invoke-Gate "Docker daemon preflight" { docker info }

    Invoke-Gate "Restore" { dotnet restore $Solution }
    Invoke-Gate "Release build" { dotnet build $Solution --configuration $Configuration --no-restore }

    Invoke-Gate "Unit, integration and architecture tests" {
        dotnet test $Solution `
            --configuration $Configuration `
            --no-build `
            --results-directory $resultsRoot `
            --logger "trx;LogFileName=shopera-tests.trx" `
            --collect "XPlat Code Coverage"
    }

    Invoke-Gate "Container image build" { docker build --tag "shopera-api:release-validation" . }

    Write-Host "`nAll configured release validation gates passed." -ForegroundColor Green
    Write-Host "Artifacts: $resultsRoot"
}
catch {
    Write-Error $_
    Write-Host "Validation did not pass. Review the transcript and test artifacts in: $resultsRoot" -ForegroundColor Red
    exit 1
}
finally {
    Stop-Transcript | Out-Null
}
