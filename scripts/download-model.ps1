#Requires -Version 7.0
param(
    [string]$Root = (Join-Path $PSScriptRoot '../models'),
    [string[]]$Language = @('fa'),
    [switch]$Check
)

$project = Join-Path $PSScriptRoot '../tools/TinyAsr.Models'
if ($Check) {
    dotnet run --project $project -c Release -- check
} else {
    dotnet run --project $project -c Release -- install $Root @Language
}
exit $LASTEXITCODE
