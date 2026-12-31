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
$package = Join-Path $destination 'TinyAsr.NET.0.1.0.nupkg'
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
