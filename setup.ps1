<#
.SYNOPSIS
    Download the DNE database, import it into the Lucene index, and start the API.

.PARAMETER DbPath
    Path for the SQLite database (dne.db). Default: .\dne.db

.PARAMETER SkipDownload
    Skip the uvx edne-correios-loader step (database already exists).

.PARAMETER SkipImport
    Skip the Lucene import step (index already built).

.PARAMETER SkipRun
    Build and import only; do not start the API.

.EXAMPLE
    .\setup.ps1
    .\setup.ps1 -SkipDownload
    .\setup.ps1 -SkipDownload -SkipImport
    .\setup.ps1 -SkipRun
#>
param(
    [string]$DbPath       = "dne.db",
    [switch]$SkipDownload,
    [switch]$SkipImport,
    [switch]$SkipRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Step([string]$msg) {
    Write-Host "`n==> $msg" -ForegroundColor Cyan
}

# --- Download ---
if (-not $SkipDownload) {
    Step "Downloading DNE data into $DbPath"
    uvx edne-correios-loader load --database-url "sqlite:///$DbPath"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# --- Build ---
Step "Building project"
dotnet build --configuration Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# --- Import ---
if (-not $SkipImport) {
    if (-not (Test-Path $DbPath)) {
        Write-Error "Database not found: $DbPath  (run without -SkipDownload to generate it)"
        exit 1
    }

    Step "Importing $DbPath into Lucene index"
    dotnet run --configuration Release --no-build -- import $DbPath
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# --- Run ---
if (-not $SkipRun) {
    Step "Starting API"
    dotnet run --configuration Release --no-build
}
