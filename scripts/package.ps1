#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'
$version = ([xml](Get-Content "$root/Directory.Build.props" -Raw)).SelectSingleNode('/Project/PropertyGroup/TinyAsrReleaseVersion').InnerText
$signing = Get-Content "$root/packaging/signing.json" -Raw | ConvertFrom-Json
if (!(Test-Path "$root/.signing/TinyAsr.snk")) { throw 'Release packaging requires the private strong-name key.' }
if ([DateTime]::UtcNow.Date -ge [DateTime]::Parse($signing.reviewByUtc)) { throw 'Review the signing key before releasing.' }
if ((Get-FileHash "$root/packaging/TinyAsr.pub").Hash -ne $signing.publicKeySha256) {
    throw 'Unexpected strong-name public key.'
}
$sn = Get-ChildItem "${env:ProgramFiles(x86)}/Microsoft SDKs/Windows/v10.0A/bin" -Filter sn.exe -Recurse |
    Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending | Select-Object -First 1
if (!$sn) { throw 'Install Windows SDK .NET Framework tools to use sn.exe.' }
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
$package = Join-Path $destination "AliHm.TinyAsr.$version.nupkg"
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
    Write-Host "Verified $package"
} finally { $zip.Dispose() }

dotnet pack "$root/src/TinyAsr.Speakers" -c Release -o $destination
if ($LASTEXITCODE -ne 0) { throw 'Speaker package failed.' }

$manifest = Get-Content "$root/models/manifest.json" -Raw | ConvertFrom-Json
$ids = @('AliHm.TinyAsr', 'AliHm.TinyAsr.Speakers', 'AliHm.TinyAsr.Lid')
dotnet pack "$root/packaging/Lid.csproj" -c Release -o $destination "-p:RestoreSources=$destination" "-p:RestorePackagesPath=$root/obj/lid-packages"
if ($LASTEXITCODE -ne 0) { throw 'TinyLID package failed.' }

foreach ($id in $ids) {
    $zip = [IO.Compression.ZipFile]::OpenRead("$destination/$id.$version.nupkg")
    try {
        if ($zip.Entries.FullName -match '^(models|content|contentFiles|build|buildTransitive)/|\.(tzf|onnx|bin|gz|wav|zip|bz2)$') {
            throw "Unexpected model, fixture or build target in $id."
        }
        if (!$zip.GetEntry('README.md')) { throw "Missing README in $id." }
        $reader = [IO.StreamReader]::new($zip.GetEntry("$id.nuspec").Open())
        try { [xml]$spec = $reader.ReadToEnd() } finally { $reader.Dispose() }
        $dependencies = @($spec.package.metadata.dependencies.group.dependency)
        if ($dependencies.id -match '^AliHm\.TinyAsr\.Models(\.|$)') { throw "Model dependency in $id." }
        if ($id -eq 'AliHm.TinyAsr.Lid' -and
            ($dependencies.Count -ne 1 -or $dependencies[0].id -ne 'AliHm.TinyAsr' -or
             $dependencies[0].version -ne "[$version]" -or $zip.Entries.FullName -match '\.(dll|so)$')) {
            throw 'Unexpected TinyLID contents.'
        }
        Write-Host "Verified external model distribution for $id"
    } finally { $zip.Dispose() }
}

$managed = [ordered]@{}
foreach ($name in 'TinyAsr.NET','TinyAsr.Speakers') {
    $path = "$root/src/$name/bin/Release/net10.0/$name.dll"
    & $sn.FullName -vf $path
    if ($LASTEXITCODE -ne 0) { throw "Invalid strong name for $name." }
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($path)
    if ([Convert]::ToHexString($assembly.GetPublicKey()) -ne (Get-Content "$root/packaging/TinyAsr.pub.hex" -Raw).Trim()) {
        throw "Unexpected signing identity for $name."
    }
    $id = if ($name -eq 'TinyAsr.NET') { 'AliHm.TinyAsr' } else { 'AliHm.TinyAsr.Speakers' }
    $zip = [IO.Compression.ZipFile]::OpenRead("$destination/$id.$version.nupkg")
    try {
        $stream = $zip.GetEntry("lib/net10.0/$name.dll").Open()
        try { $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
        finally { $stream.Dispose() }
        if ($hash -ne (Get-FileHash $path).Hash) { throw "Packaged DLL mismatch for $name." }
    } finally { $zip.Dispose() }
    $library = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($path))
    $resource = if ($name -eq 'TinyAsr.NET') { 'TinyAsr.NET.models.json' } else { 'TinyAsr.Speakers.manifest.json' }
    $catalog = if ($name -eq 'TinyAsr.NET') { 'models/manifest.json' } else { 'models/speakers/manifest.json' }
    if (Compare-Object @($resource) $library.GetManifestResourceNames()) { throw "Unexpected resources in $name." }
    $stream = $library.GetManifestResourceStream($resource)
    try {
        $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))
        if ($digest -ne (Get-FileHash "$root/$catalog").Hash) { throw "Catalog mismatch in $name." }
    } finally { $stream.Dispose() }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($path)
    if ($assembly.Version.ToString() -ne "$version.0" -or $info.FileVersion -ne "$version.0") {
        throw "Unexpected managed DLL version for $name."
    }
    $managed[$name] = @{ assemblyVersion = $assembly.Version.ToString(); fileVersion = $info.FileVersion
        publicKeyToken = [Convert]::ToHexString($assembly.GetPublicKeyToken()); sha256 = $hash }
}
$digests = [ordered]@{}
foreach ($id in $ids) {
    $digests[$id] = (Get-FileHash "$destination/$id.$version.nupkg").Hash
}
$release = [ordered]@{
    version = $version
    nativeRevision = Get-Content "$root/scripts/native-sources.txt" -TotalCount 1
    nativeAssets = $assets
    modelRevision = $manifest.revision
    signing = $signing
    managed = $managed
    packages = $digests
}
$release | ConvertTo-Json -Depth 5 | Set-Content "$destination/ali-hm-$version.release.json" -Encoding utf8
