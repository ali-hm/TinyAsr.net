#Requires -Version 7.0
# Build the audited desktop C ABI without downloading the upstream model collection.
[CmdletBinding()]
param([switch]$ProfileAllocations)

$ErrorActionPreference = 'Stop'
$revision = 'c2e03f26442ab2e4b9e14c3919a85eede2f86d84'
$target = 'x86_64-pc-windows-msvc'
$destination = Join-Path $PSScriptRoot '../runtimes/win-x64/native'
if ($ProfileAllocations) {
    $destination = Join-Path $PSScriptRoot '../obj/profiling'
}
$sourceUrl = "https://raw.githubusercontent.com/dkaraush/tinyasr/$revision"
$sourceFiles = @{
    'Cargo.toml' = '23592e87e9ab4211b50490d267fc4fa648f87811'
    'include/tinyasr.h' = '2e97db74fb34a57ca76f9f52c70d263620d5b6be'
    'src/compat.rs' = '6edbe2439ea19afc8a26198aed9edf8c0469f93d'
    'src/context.rs' = 'b2074108a458ccb72cc081a052d439627b46e844'
    'src/fbank.rs' = 'febdeb0d80c9489d33a816bfc0523607b5438e20'
    'src/ffi.rs' = '4d4f8ccce059ad3fd35fedaa4b094930252cb615'
    'src/file.rs' = 'd76166887bea0dc462dc1fec28fe70b1820d5095'
    'src/kernels.rs' = '3d3684f215f753a8c4ac26c3e48bd6531633c454'
    'src/lib.rs' = '1928d3049158f03fb7bf11316b6bd689fd520e86'
    'src/lid/ffi.rs' = '10804f66b676f3252448dc6c2235b66fd9039ec5'
    'src/lid/gemm.rs' = '41661ef2802f53588dac1a25635dc020cdecfa0d'
    'src/lid/mod.rs' = '9b950bfff36681bcf38ba99db072c9ab967539eb'
    'src/model.rs' = 'd9b258861e0ffac110e8292eb1102e96e2417216'
    'src/no_std_runtime.rs' = '5ff1bd27becf34e61c227847e67ee68bc4b36775'
    'src/onnx.rs' = '6835a91c979cbbdaa8c4d21573bd27d5ddd08d4f'
    'src/par.rs' = 'd76c87d8bf20d4d2eba91fb5dd18155aaff2ded6'
    'src/pool.rs' = '919ac62a427ff66c772b49bfcdb0d8f0532cdf85'
    'src/session.rs' = '21ba6570779dc511cde440abbad5007941c735fe'
    'src/text.rs' = '6359e554c5b568146d430256ee97fc419bdcf20a'
    'src/tinypar.rs' = 'd4dd3a7f6eaea9dea96283702713bf1239bc37ac'
    'src/vad.rs' = '2acc62ea2a3d7727bbe1dcefd0de54e8db82f739'
    'src/zapformer.rs' = '7a54c7270b1f40f0f43ee1199f187bddc9e7bab5'
    'LICENSE' = 'd645695673349e3947e8e5ae42332d0ac3164cd7'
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

function Get-VerifiedSource([string]$Root) {
    foreach ($entry in $sourceFiles.GetEnumerator()) {
        $path = Join-Path $Root $entry.Key
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        Invoke-WebRequest "$sourceUrl/$($entry.Key)" -OutFile $path -TimeoutSec 30
        # The upstream Git blob ID includes the object type and length.
        $bytes = [IO.File]::ReadAllBytes($path)
        $prefix = [Text.Encoding]::ASCII.GetBytes("blob $($bytes.Length)`0")
        $digest = [Convert]::ToHexString([Security.Cryptography.SHA1]::HashData([byte[]]($prefix + $bytes)))
        if ($digest -ne $entry.Value) { throw "Unexpected source content in $($entry.Key)." }
    }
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

    Write-Host "Building TinyASR $revision"
    Get-VerifiedSource $root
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

    $null = [IO.Directory]::CreateDirectory($destination)
    [IO.File]::Copy("$root/LICENSE", "$destination/TinyASR-LICENSE.txt", $true)
    [IO.File]::Copy($dll, "$destination/tinyasr.dll", $true)
    Get-FileHash "$destination/tinyasr.dll" | Select-Object -ExpandProperty Hash
} finally {
    $env:CARGO_TARGET_DIR = $previousTargetDirectory
    $work.Delete($true)
}
