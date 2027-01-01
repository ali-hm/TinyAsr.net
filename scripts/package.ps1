#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'
$assets = @{
    'runtimes/win-x64/native/tinyasr.dll' = '2220C809B65BC77C6A46D25714061D85A2AB72A528B4C20593723C5FD91F0B50'
    'runtimes/linux-x64/native/libtinyasr.so' = 'E274EBE877C01A2AC1A50473B329183B393CE915125E075C11056147F4DC1CDB'
}
$destination = Join-Path $root 'obj/packages'
foreach ($name in $assets.Keys) {
    if ((Get-FileHash (Join-Path $root $name)).Hash -ne $assets[$name]) {
        throw "Unverified native library $name. Review the build and update the release hashes."
    }
}
dotnet pack "$root/src/TinyAsr.NET" -c Release -o $destination -p:TinyAsrEmbedWindows=false
if ($LASTEXITCODE -ne 0) { throw 'Pack failed.' }
$package = Join-Path $destination 'AliHm.TinyAsr.0.1.0.nupkg'
$zip = [IO.Compression.ZipFile]::OpenRead($package)
try {
    $native = @($zip.Entries.FullName | Where-Object { $_ -like 'runtimes/*' })
    if (Compare-Object @($assets.Keys) $native) { throw 'Unexpected runtime assets.' }
    foreach ($name in $assets.Keys) {
        $stream = $zip.GetEntry($name).Open()
        try {
            $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))
            if ($hash -ne $assets[$name]) { throw "Packaged hash mismatch for $name." }
        } finally { $stream.Dispose() }
    }
    foreach ($name in 'LICENSE', 'NOTICE', 'TinyASR-LICENSE.txt', 'README.md', 'lib/net10.0/TinyAsr.NET.dll') {
        if (!$zip.GetEntry($name)) { throw "Missing $name" }
    }
    if ($zip.Entries.FullName -match '\.(tzf|onnx|bin|gz|wav)$') { throw 'Unexpected model or fixture.' }
    Write-Host "Verified $package"
} finally { $zip.Dispose() }

dotnet pack "$root/src/TinyAsr.Speakers" -c Release -o $destination
if ($LASTEXITCODE -ne 0) { throw 'Speaker package failed.' }

$manifest = Get-Content "$root/models/manifest.json" -Raw | ConvertFrom-Json
$packs = @(
    @{ Code = 'Fa'; Pack = 'fa'; Title = 'Persian' }
    @{ Code = 'En'; Pack = 'en-ru-uk'; Title = 'English and Russian and Ukrainian' }
    @{ Code = 'De'; Pack = 'fr-de'; Title = 'German and French' }
    @{ Code = 'Ar'; Pack = 'ar'; Title = 'Arabic' }
    @{ Code = 'It'; Pack = 'en-es-it-pt'; Title = 'Italian and English and Spanish and Portuguese' }
    @{ Code = 'Lid'; Pack = 'lid'; Title = 'language detection' }
)
foreach ($pack in $packs) {
    $id = "AliHm.TinyAsr.Models.$($pack.Code)"
    $dir = "models/$($pack.Pack)"
    $model = if ($pack.Code -eq 'Lid') { $manifest.detector } else {
        $manifest.packs | Where-Object pack -eq $pack.Pack
    }
    $filename = if ($pack.Code -eq 'Lid') { 'tinylid.bin' } else { 'model.tzf' }
    $hashes = @{ "$dir/$filename" = $model.sha256; "$dir/silero_vad.onnx" = $manifest.vad.sha256 }
    foreach ($path in $hashes.Keys) {
        if ((Get-FileHash "$root/$path").Hash -ne $hashes[$path]) { throw "Unverified model $path" }
    }
    dotnet pack "$root/packaging/Models.csproj" -c Release -o $destination "-p:ModelCode=$($pack.Code)" `
        "-p:ModelPack=$($pack.Pack)" "-p:ModelTitle=$($pack.Title)"
    if ($LASTEXITCODE -ne 0) { throw "Pack failed for $id." }
    $package = "$destination/$id.0.1.0.nupkg"
    $zip = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        $files = @($zip.Entries.FullName | Where-Object { $_ -like 'models/*' })
        if (Compare-Object @($hashes.Keys) $files) { throw "Unexpected model assets for $id." }
        foreach ($path in $hashes.Keys) {
            $stream = $zip.GetEntry($path).Open()
            try { $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ($hash -ne $hashes[$path]) { throw "Packaged hash mismatch for $path." }
        }
        foreach ($name in 'README.md', 'manifest.json', 'Silero-VAD-LICENSE.txt', 'TinyASR-LICENSE.txt', "buildTransitive/$id.targets") {
            if (!$zip.GetEntry($name)) { throw "Missing $name in $id." }
        }
        Write-Host "Verified $package"
    } finally { $zip.Dispose() }
}

$ids = @('AliHm.TinyAsr', 'AliHm.TinyAsr.Speakers') +
    @('Fa','En','De','Ar','It','Lid' | ForEach-Object { "AliHm.TinyAsr.Models.$_" })
$digests = [ordered]@{}
foreach ($id in $ids) {
    $digests[$id] = (Get-FileHash "$destination/$id.0.1.0.nupkg").Hash
}
$digests | ConvertTo-Json | Set-Content "$destination/ali-hm-0.1.0.sha256.json" -Encoding utf8
