#Requires -Version 7.0
param([string]$Root = (Join-Path $PSScriptRoot '../models'))

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($Root)
$manifest = Get-Content "$PSScriptRoot/../models/speakers/manifest.json" -Raw | ConvertFrom-Json
$folder = Join-Path $root 'speakers'
$null = [IO.Directory]::CreateDirectory($folder)
$stage = [IO.Directory]::CreateTempSubdirectory('TinyAsr-Speakers-')
try {
    foreach ($name in 'segmentation', 'embedding') {
        $asset = $manifest.$name
        $target = Join-Path $folder "$name.onnx"
        if ((Test-Path -LiteralPath $target) -and (Get-FileHash $target).Hash -eq $asset.sha256) {
            Write-Host "Verified $target"
            continue
        }
        $archive = Join-Path $stage.FullName "$name.download"
        Invoke-WebRequest $asset.url -OutFile $archive -TimeoutSec 300
        $candidate = $archive
        if ($asset.member) {
            if ((Get-FileHash $archive).Hash -ne $asset.archiveSha256) { throw "Archive mismatch for $name" }
            tar -xf $archive -C $stage.FullName $asset.member
            if ($LASTEXITCODE -ne 0) { throw "Cannot extract $name" }
            $candidate = Join-Path $stage.FullName $asset.member
        }
        if ((Get-FileHash $candidate).Hash -ne $asset.sha256) { throw "Model mismatch for $name" }
        $pending = Join-Path $folder ([IO.Path]::GetRandomFileName())
        try {
            [IO.File]::Copy($candidate, $pending)
            if ((Get-FileHash $pending).Hash -ne $asset.sha256) { throw "Staged model mismatch for $name" }
            [IO.File]::Move($pending, $target, $true)
        } finally { [IO.File]::Delete($pending) }
        Write-Host "Verified $target"
    }
} finally { $stage.Delete($true) }
