#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$folder = "$root/obj/packages"
$version = ([xml](Get-Content "$root/Directory.Build.props" -Raw)).SelectSingleNode('/Project/PropertyGroup/TinyAsrReleaseVersion').InnerText
$release = Get-Content "$folder/ali-hm-$version.release.json" -Raw | ConvertFrom-Json -AsHashtable
if ($release.signing.publicKeySha256 -ne (Get-FileHash "$root/packaging/TinyAsr.pub").Hash) {
    throw 'The release must use the approved strong-name identity.'
}
if ($release.version -ne $version) { throw 'Release version mismatch.' }
$checksums = $release.packages
$ids = @('AliHm.TinyAsr', 'AliHm.TinyAsr.Speakers', 'AliHm.TinyAsr.Lid')
if (Compare-Object $ids @($checksums.Keys)) { throw 'Unexpected package IDs in release record.' }
if (!$env:NUGET_API_KEY) {
    $env:NUGET_API_KEY = [Environment]::GetEnvironmentVariable('NUGET_API_KEY', 'User')
}
$feed = 'https://api.nuget.org/v3/index.json'
foreach ($id in $ids) {
    $file = "$folder/$id.$version.nupkg"
    if (!(Test-Path -LiteralPath $file)) { throw "Missing $file" }
    if ((Get-FileHash $file).Hash -ne $checksums[$id]) { throw "Release digest mismatch for $id." }
    if ((Get-Item $file).Length -gt 250MB) { throw "Package too large. $file" }
}
foreach ($id in $ids) {
    dotnet nuget push "$folder/$id.$version.nupkg" --source $feed --no-symbols --timeout 300
    if ($LASTEXITCODE -ne 0) { throw "Publishing failed for $id. Verify the feed before retrying." }
}
