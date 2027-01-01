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
    if ($zip.Entries.FullName -match '\.(tzf|onnx|bin|gz|wav)$') { throw 'Unexpected model or fixture.' }
    Write-Host "Verified $package"
} finally { $zip.Dispose() }

dotnet pack "$root/src/TinyAsr.Speakers" -c Release -o $destination
if ($LASTEXITCODE -ne 0) { throw 'Speaker package failed.' }

$manifest = Get-Content "$root/models/manifest.json" -Raw | ConvertFrom-Json
$packs = @(
    @{ Code = 'Fa'; Pack = 'fa'; Title = 'Persian' }
    @{ Code = 'EnRuUk'; Legacy = 'En'; Pack = 'en-ru-uk'; Title = 'English and Russian and Ukrainian' }
    @{ Code = 'FrDe'; Legacy = 'De'; Pack = 'fr-de'; Title = 'French and German' }
    @{ Code = 'Ar'; Pack = 'ar'; Title = 'Arabic' }
    @{ Code = 'EnEsItPt'; Legacy = 'It'; Pack = 'en-es-it-pt'; Title = 'English and Spanish and Italian and Portuguese' }
    @{ Code = 'Lid'; Pack = 'lid'; Title = 'language detection' }
)
$readmes = [IO.Directory]::CreateDirectory("$root/obj/package-readmes").FullName
function Write-ModelReadme($id, $pack, $template, $code, $dependency) {
    $text = Get-Content "$root/packaging/$template" -Raw
    $text = $text.Replace('{{ID}}', $id).Replace('{{PACK}}', $pack.Pack).Replace('{{LANG}}', $code)
    $languages = ($pack.Title -replace ' and (?=.* and )', ', ')
    $text = $text.Replace('{{LANGUAGES}}', $languages).Replace('{{DEPENDENCY}}', $dependency)
    $file = "$readmes/$id.md"
    [IO.File]::WriteAllText($file, $text)
    return $file
}
$ids = @('AliHm.TinyAsr', 'AliHm.TinyAsr.Speakers')
foreach ($pack in $packs) {
    $id = "AliHm.TinyAsr.Models.$($pack.Code)"
    $ids += $id
    $dir = "models/$($pack.Pack)"
    $model = if ($pack.Code -eq 'Lid') { $manifest.detector } else {
        $manifest.packs | Where-Object pack -eq $pack.Pack
    }
    $filename = if ($pack.Code -eq 'Lid') { 'tinylid.bin' } else { 'model.tzf' }
    $hashes = @{ "$dir/$filename" = $model.sha256; "$dir/silero_vad.onnx" = $manifest.vad.sha256 }
    foreach ($path in $hashes.Keys) {
        if ((Get-FileHash "$root/$path").Hash -ne $hashes[$path]) { throw "Unverified model $path" }
    }
    $readme = if ($pack.Code -eq 'Lid') { "$root/packaging/Models.Lid.md" } else {
        Write-ModelReadme $id $pack 'Models.md' ($model.languages[0]) ''
    }
    dotnet pack "$root/packaging/Models.csproj" -c Release -o $destination "-p:ModelCode=$($pack.Code)" `
        "-p:ModelPack=$($pack.Pack)" "-p:ModelTitle=$($pack.Title)" "-p:ReadmeSource=$readme"
    if ($LASTEXITCODE -ne 0) { throw "Pack failed for $id." }
    $package = "$destination/$id.$version.nupkg"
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

$aliases = @(
    @{ Id = 'AliHm.TinyAsr.Lid'; Dependency = 'AliHm.TinyAsr' }
    foreach ($pack in $packs | Where-Object Legacy) {
        @{ Id = "AliHm.TinyAsr.Models.$($pack.Legacy)"; Dependency = "AliHm.TinyAsr.Models.$($pack.Code)" }
    }
)
foreach ($alias in $aliases) {
    $id = $alias.Id
    $ids += $id
    $readme = if ($id -eq 'AliHm.TinyAsr.Lid') { "$root/packaging/Lid.md" } else {
        $pack = $packs | Where-Object { "AliHm.TinyAsr.Models.$($_.Legacy)" -eq $id }
        Write-ModelReadme $id $pack 'Compatibility.md' ($pack.Legacy.ToLowerInvariant()) $alias.Dependency
    }
    dotnet pack "$root/packaging/Compatibility.csproj" -c Release -o $destination `
        "-p:AliasId=$id" "-p:DependencyId=$($alias.Dependency)" "-p:ReadmeSource=$readme" "-p:RestoreSources=$destination"
    if ($LASTEXITCODE -ne 0) { throw "Compatibility pack failed for $id." }
    $zip = [IO.Compression.ZipFile]::OpenRead("$destination/$id.$version.nupkg")
    try {
        $entry = $zip.GetEntry("$id.nuspec")
        $reader = [IO.StreamReader]::new($entry.Open())
        try { [xml]$spec = $reader.ReadToEnd() } finally { $reader.Dispose() }
        $dependencies = @($spec.package.metadata.dependencies.group.dependency)
        if ($dependencies.Count -ne 1 -or $dependencies[0].id -ne $alias.Dependency -or
            $dependencies[0].version -ne "[$version]" -or $zip.Entries.FullName -match '^(models|build|buildTransitive|runtimes)/|\.(dll|so|onnx|tzf|bin)$') {
            throw "Unexpected compatibility contents for $id."
        }
        Write-Host "Verified dependency-only package $id"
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
