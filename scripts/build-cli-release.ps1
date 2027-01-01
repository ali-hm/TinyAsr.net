#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$version = ([xml](Get-Content "$root/Directory.Build.props" -Raw)).SelectSingleNode('/Project/PropertyGroup/TinyAsrReleaseVersion').InnerText
$record = "$root/obj/packages/ali-hm-$version.release.json"
if (!(Test-Path $record) -and $version -eq '0.2.0') { $record = "$root/specs/014-model-pack-names/release.json" }
$release = Get-Content $record -Raw | ConvertFrom-Json
if ($release.version -ne $version) { throw 'Use the release record for the current package version.' }
if (!(Test-Path "$root/.signing/TinyAsr.snk") -or [DateTime]::UtcNow.Date -ge [DateTime]::Parse($release.signing.reviewByUtc)) {
    throw 'A current strong-name key is required.'
}
$sn = Get-ChildItem "${env:ProgramFiles(x86)}/Microsoft SDKs/Windows/v10.0A/bin" -Filter sn.exe -Recurse |
    Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending | Select-Object -First 1
if (!$sn) { throw 'Install Windows SDK .NET Framework tools to use sn.exe.' }
$destination = [IO.Directory]::CreateDirectory("$root/obj/cli-release/$version").FullName
$stage = [IO.Directory]::CreateDirectory("$destination/build-$([guid]::NewGuid())").FullName
$checksums = foreach ($rid in 'win-x64', 'linux-x64') {
    $out = "$stage/$rid"
    dotnet publish "$root/src/TinyAsr.Cli" -c Release -r $rid --self-contained true -o $out `
        -p:TinyAsrCliAutoDownload=true -p:DebugType=None -p:UseSharedCompilation=false -p:NuGetAudit=false -v:q
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid." }
    # A Windows host can contribute its own native DLL to the Linux publish graph.
    if ($rid -eq 'linux-x64') { [IO.File]::Delete("$out/tinyasr.dll") }
    foreach ($library in Get-ChildItem -LiteralPath $out -Filter '*.lib' -File) { $library.Delete() }
    $native = if ($rid -eq 'win-x64') { 'tinyasr.dll' } else { 'libtinyasr.so' }
    if ((Get-FileHash "$out/$native").Hash -ne $release.nativeAssets."runtimes/$rid/native/$native") {
        throw "Unexpected native asset for $rid."
    }
    foreach ($name in 'TinyAsr.NET', 'TinyAsr.Speakers', 'TinyAsr.Cli') {
        $path = "$out/$name.dll"
        & $sn.FullName -vf $path | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Invalid strong name for $name." }
        $assembly = [Reflection.AssemblyName]::GetAssemblyName($path)
        if ($assembly.Version.ToString() -ne "$version.0" -or
            [Convert]::ToHexString($assembly.GetPublicKeyToken()) -ne $release.managed.'TinyAsr.NET'.publicKeyToken) {
            throw "Unexpected version or signing identity for $name."
        }
    }
    if (Get-ChildItem $out -Recurse -File -Include '*.onnx','*.tzf','*.bin','*.snk') {
        throw 'Unexpected model or key file.'
    }
    $assets = Get-Content "$root/src/TinyAsr.Cli/obj/project.assets.json" -Raw | ConvertFrom-Json
    $packages = $assets.project.restore.packagesPath
    $frameworks = (Get-Content "$out/TinyAsr.Cli.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks
    $runtimeVersion = ($frameworks | Where-Object { $_.name -eq 'Microsoft.NETCore.App' }).version
    $runtime = "microsoft.netcore.app.runtime.$rid/$runtimeVersion"
    $onnx = $assets.libraries.PSObject.Properties.Name | Where-Object { $_ -like 'Microsoft.ML.OnnxRuntime/*' }
    Copy-Item "$root/LICENSE", "$root/NOTICE", "$root/runtimes/$rid/native/TinyASR-LICENSE.txt" -Destination $out
    $readme = Get-Content "$root/packaging/CLI.md" -Raw
    [IO.File]::WriteAllText("$out/README.md", $readme.Replace('{{VERSION}}', $version))
    Copy-Item "$root/packaging/SharpZipLib-LICENSE.txt" "$out/SharpZipLib-LICENSE.txt"
    Copy-Item "$root/models/Silero-VAD-LICENSE.txt", "$root/models/speakers/SEGMENTATION-LICENSE.txt" -Destination $out
    Copy-Item "$root/models/README.md" "$out/MODELS.md"
    Copy-Item "$root/models/speakers/README.md" "$out/SPEAKERS.md"
    Copy-Item "$packages/$runtime/LICENSE.TXT" "$out/dotnet-LICENSE.txt"
    Copy-Item "$packages/$runtime/THIRD-PARTY-NOTICES.TXT" "$out/dotnet-NOTICES.txt"
    Copy-Item "$packages/$onnx/LICENSE" "$out/ONNX-LICENSE.txt"
    Copy-Item "$packages/$onnx/ThirdPartyNotices.txt" "$out/ONNX-NOTICES.txt"
    $base = "TinyAsr.Cli-$version-$rid"
    if ($rid -eq 'win-x64') {
        $archive = "$base.zip"
        [IO.Compression.ZipFile]::CreateFromDirectory($out, "$stage/$archive")
    } else {
        $archive = "$base.tar.gz"
        $stream = [IO.File]::Create("$stage/$archive")
        try {
            $gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionLevel]::Optimal)
            $tar = [System.Formats.Tar.TarWriter]::new($gzip)
            try {
                foreach ($file in Get-ChildItem -LiteralPath $out -Recurse -File) {
                    $name = [IO.Path]::GetRelativePath($out, $file.FullName).Replace('\', '/')
                    $entry = [System.Formats.Tar.PaxTarEntry]::new('RegularFile', $name)
                    $entry.Mode = if ($name -eq 'TinyAsr.Cli') { [IO.UnixFileMode]493 } else { [IO.UnixFileMode]420 }
                    $entry.DataStream = $file.OpenRead()
                    try { $tar.WriteEntry($entry) } finally { $entry.DataStream.Dispose() }
                }
            } finally { $tar.Dispose() }
        } finally { $stream.Dispose() }
    }
    $hash = (Get-FileHash "$stage/$archive").Hash.ToLowerInvariant()
    "$hash  $archive"
}
[IO.File]::WriteAllText("$stage/SHA256SUMS", ($checksums -join "`n") + "`n", [Text.Encoding]::ASCII)
foreach ($file in Get-ChildItem -LiteralPath $stage -File) {
    [IO.File]::Move($file.FullName, "$destination/$($file.Name)", $true)
}
Get-Content "$destination/SHA256SUMS"
