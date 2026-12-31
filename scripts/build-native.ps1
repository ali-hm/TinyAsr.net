#Requires -Version 7.0
# Build the audited desktop C ABI without downloading the upstream model collection.
[CmdletBinding()]
param([switch]$ProfileAllocations, [switch]$Check, [string]$Revision, [string]$SourceCache)

$ErrorActionPreference = 'Stop'
$pinned = Get-Content "$PSScriptRoot/native-sources.txt" -TotalCount 1
if ($Revision -and $Revision -ne $pinned) { throw "Unaudited revision $Revision. Review the ABI and update the source manifest first." }
if ($Check) {
    $latest = (Invoke-RestMethod 'https://api.github.com/repos/dkaraush/tinyasr/commits/main' -TimeoutSec 30).sha
    if ($latest -notmatch '^[0-9a-f]{40}\z') { throw 'Cannot determine upstream revision.' }
    Write-Host "Approved $pinned | upstream $latest"
    if ($latest -ne $pinned) { Write-Host 'Upstream changes require audit before rebuilding.' }
    return
}
$target = 'x86_64-pc-windows-msvc'
$destination = Join-Path $PSScriptRoot '../runtimes/win-x64/native'
if ($ProfileAllocations) {
    $destination = Join-Path $PSScriptRoot '../obj/profiling'
}
function Test-Prerequisites {
    if (!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture -ne 'X64') {
        throw 'Run this build in Windows x64 PowerShell.'
    }
    foreach ($tool in 'rustup', 'rustc', 'cargo') {
        if (!(Get-Command $tool -ErrorAction SilentlyContinue)) {
            throw "Install the Rust MSVC toolchain with rustup. Missing $tool."
        }
        & $tool --version | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Cannot run $tool." }
    }
    $compiler = rustc -Vv
    if ($compiler -notcontains "host: $target" -or (rustup target list --installed) -notcontains $target) {
        throw "Install and select the $target Rust toolchain."
    }
    $version = [version](($compiler | Where-Object { $_ -like 'release: *' }).Substring(9))
    if ($version -lt [version]'1.85.0') { throw 'Rust edition 2024 requires Rust 1.85 or newer.' }
    rustup check | Out-Host
    if ($LASTEXITCODE -ne 0) { Write-Warning 'Update check unavailable. Using the installed toolchain.' }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    if (!(Test-Path $vswhere)) { throw 'Install Visual Studio Build Tools with the C++ x64 toolset.' }
    $vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if (!$vs) { throw 'Install MSVC x64/x86 build tools in Visual Studio Installer.' }
    $tools = Get-ChildItem "$vs/VC/Tools/MSVC" -Directory | Sort-Object Name -Descending | Select-Object -First 1
    if (!$tools) { throw 'Missing MSVC tools. Repair Visual Studio C++ build tools.' }
    $bin = Join-Path $tools.FullName 'bin/Hostx64/x64'
    foreach ($name in 'cl.exe', 'link.exe', 'dumpbin.exe') {
        if (!(Test-Path "$bin/$name")) { throw "Missing $name. Repair the MSVC x64 build tools." }
    }
    $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10'
    $sdk = Get-ChildItem "$kits/Lib" -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | Where-Object {
            (Test-Path "$kits/Include/$($_.Name)/um/Windows.h") -and
            (Test-Path "$($_.FullName)/um/x64/kernel32.lib") -and
            (Test-Path "$($_.FullName)/um/x64/dbghelp.lib") -and
            (Test-Path "$($_.FullName)/ucrt/x64/ucrt.lib")
        } | Select-Object -First 1
    if (!$sdk) { throw 'Install the Windows SDK headers and x64 libraries in Visual Studio Installer.' }
    if (![System.Runtime.Intrinsics.X86.Sse2]::IsSupported) { throw 'The Windows x64 build requires SSE2.' }
    Write-Host "MSVC $($tools.Name), SDK $($sdk.Name), AVX2 $([System.Runtime.Intrinsics.X86.Avx2]::IsSupported), FMA $([System.Runtime.Intrinsics.X86.Fma]::IsSupported)"
    return "$bin/dumpbin.exe"
}

$dumpbin = Test-Prerequisites
$work = [IO.Directory]::CreateTempSubdirectory('TinyAsr-Build-')
try {
    $root = $work.FullName
    # Keep compiler output and caches outside the checkout.
    $previousTargetDirectory = $env:CARGO_TARGET_DIR
    $env:CARGO_TARGET_DIR = "$root/target"
    'fn main() { println!("TinyAsr Windows x64 probe OK"); }' | rustc --target $target -o "$root/probe.exe" -
    if ($LASTEXITCODE -ne 0) { throw 'Rust compile or link failed. Check MSVC and the Windows SDK.' }
    & "$root/probe.exe"
    if ($LASTEXITCODE -ne 0) { throw 'The Rust probe failed to execute.' }

    Write-Host "Building TinyASR $pinned"
    $fetch = @("$PSScriptRoot/fetch-native.py", $root)
    if ($SourceCache) { $fetch += $SourceCache }
    python @fetch
    if ($LASTEXITCODE -ne 0) { throw 'Source verification failed.' }
    if ($ProfileAllocations) {
        [IO.File]::Copy("$PSScriptRoot/../tests/native/allocations.rs", "$root/src/allocations.rs")
        [IO.File]::AppendAllText("$root/src/lib.rs", "`nmod allocations;`n")
    }
    cargo rustc --offline --release --lib --features c-api --crate-type cdylib --manifest-path "$root/Cargo.toml"
    if ($LASTEXITCODE -ne 0) { throw 'TinyASR shared library build failed.' }
    $dll = "$root/target/release/tinyasr.dll"
    $exports = & $dumpbin /exports $dll
    if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect DLL exports.' }
    # Exclude usage examples and references in comments from the declaration count.
    $header = (Get-Content "$root/include/tinyasr.h" -Raw) -replace '(?s)/\*.*?\*/', ''
    $expected = [regex]::Matches($header, '\b(tinyasr_\w+)\(') | ForEach-Object { $_.Groups[1].Value }
    $actual = $exports | ForEach-Object { if ($_ -match '\s(tinyasr_\w+)\s*$') { $Matches[1] } }
    if ($expected.Count -ne 26 -or (Compare-Object $expected $actual)) {
        throw 'The DLL exports differ from the audited TinyASR header.'
    }
    Write-Host "Verified $($actual.Count) ASR exports"
    & $dumpbin /dependents $dll
    if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect runtime dependencies.' }

    if (!$ProfileAllocations) {
        python "$PSScriptRoot/../tests/native/smoke.py" --dll $dll
        if ($LASTEXITCODE -ne 0) { throw 'Candidate failed Persian recognition.' }
    }
    $null = [IO.Directory]::CreateDirectory($destination)
    [IO.File]::Copy("$root/LICENSE", "$destination/TinyASR-LICENSE.txt", $true)
    $staged = Join-Path $destination ([IO.Path]::GetRandomFileName())
    try {
        [IO.File]::Copy($dll, $staged)
        if ((Get-FileHash $staged).Hash -ne (Get-FileHash $dll).Hash) { throw 'Staged copy mismatch.' }
        [IO.File]::Move($staged, "$destination/tinyasr.dll", $true)
    } finally {
        [IO.File]::Delete($staged)
    }
    Get-FileHash "$destination/tinyasr.dll" | Select-Object -ExpandProperty Hash
} finally {
    $env:CARGO_TARGET_DIR = $previousTargetDirectory
    $work.Delete($true)
}
