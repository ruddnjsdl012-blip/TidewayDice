# Optional Windows shortcut. The build also works directly with dotnet run --project Tools/Pack -c Release.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    dotnet run --project Tools/Pack -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Packaging or verification failed.' }
} finally {
    Pop-Location
}
Write-Output 'Verified Windows ZIP is in Builds.'
