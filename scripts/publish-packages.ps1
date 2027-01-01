#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$folder = "$root/obj/packages"
$ids = @('AliHm.TinyAsr', 'AliHm.TinyAsr.Speakers') +
    @('Fa','En','De','Ar','It','Lid' | ForEach-Object { "AliHm.TinyAsr.Models.$_" })
if (!$env:NUGET_API_KEY) {
    $env:NUGET_API_KEY = [Environment]::GetEnvironmentVariable('NUGET_API_KEY', 'User')
}
$feed = 'https://api.nuget.org/v3/index.json'
$checksums = Get-Content "$folder/ali-hm-0.1.0.sha256.json" -Raw | ConvertFrom-Json -AsHashtable
foreach ($id in $ids) {
    $file = "$folder/$id.0.1.0.nupkg"
    if (!(Test-Path -LiteralPath $file)) { throw "Missing $file" }
    if ((Get-FileHash $file).Hash -ne $checksums[$id]) { throw "Release digest mismatch for $id." }
    if ((Get-Item $file).Length -gt 250MB) { throw "Package too large. $file" }
}
foreach ($id in $ids) {
    dotnet nuget push "$folder/$id.0.1.0.nupkg" --source $feed --no-symbols --timeout 300
    if ($LASTEXITCODE -ne 0) { throw "Publishing failed for $id. Verify the feed before retrying." }
}
