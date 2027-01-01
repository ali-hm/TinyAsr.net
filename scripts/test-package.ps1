#Requires -Version 7.0
param([ValidateSet('win-x64', 'linux-x64')][string]$Rid = [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier,
    [string]$RuntimeFeed = 'https://api.nuget.org/v3/index.json')

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$project = "$root/tests/packaging/Consumer.csproj"
$env:NUGET_PACKAGES = Join-Path $root "obj/consumer-$([guid]::NewGuid())"
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_BUNDLE_EXTRACT_BASE_DIR = Join-Path $env:NUGET_PACKAGES 'bundles'
foreach ($mode in 'framework','self-contained','single-file') {
    $self = $mode -ne 'framework'
    $single = $mode -eq 'single-file'
    $destination = Join-Path $env:NUGET_PACKAGES $mode
    dotnet publish $project -c Release -r $Rid --self-contained $self -p:PublishSingleFile=$single `
        -p:IncludeNativeLibrariesForSelfExtract=$single -p:DebugType=None `
        -p:RestoreSources="$root/obj/packages%3B$RuntimeFeed" -o $destination
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $Rid $mode." }
    $name = if ($Rid -eq 'win-x64') { 'Consumer.exe' } else { 'Consumer' }
    if ($single -and (Get-ChildItem $destination -File).Count -ne 1) { throw 'Unexpected application sidecar.' }
    foreach ($asset in 'model.tzf','silero_vad.onnx') {
        $path = "models/fa/$asset"
        if ((Get-FileHash "$destination/$path").Hash -ne (Get-FileHash "$root/$path").Hash) {
            throw "Published asset mismatch for $path."
        }
    }
    if ($Rid -eq [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier) {
        & "$destination/$name" "$destination/models/fa/model.tzf" "$root/tests/native/fixtures/persian-digits.wav"
        if ($LASTEXITCODE -ne 0) { throw "Recognition failed for $Rid $mode." }
        Write-Host "PASS $Rid $mode"
    } else {
        Write-Host "Published $Rid $mode to $destination. Run it on the target architecture."
    }
}
