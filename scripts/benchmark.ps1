#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $runner = 'tests/TinyAsr.IntegrationTests/bin/Release/net10.0/TinyAsr.IntegrationTests.dll'
    $profile = 'obj/profiling/tinyasr.dll'
    if (!(Test-Path $runner) -or !(Test-Path $profile)) {
        throw 'Build the Release test runner and run scripts/build-native.ps1 -ProfileAllocations first.'
    }
    $runs = foreach ($diagnostic in $false, $true) {
        foreach ($threads in 1, 4) {
            foreach ($parallel in 1, 2) {
                foreach ($path in 'native', 'sdk') {
                    $arguments = @($runner, '--benchmark', $path, $threads, $parallel)
                    if ($diagnostic) { $arguments += $profile }
                    $result = & dotnet @arguments
                    if ($LASTEXITCODE -ne 0) { throw "Failed $path, $threads threads, $parallel requests." }
                    $run = $result | ConvertFrom-Json
                    Write-Host "$path threads=$threads parallel=$parallel diagnostic=$diagnostic"
                    $run
                }
            }
        }
    }
    foreach ($key in 'transcript', 'inputHash', 'modelHash', 'vadHash') {
        if (@($runs.$key | Sort-Object -Unique).Count -ne 1) { throw "Mismatched $key" }
    }
    foreach ($group in ($runs | Group-Object diagnostic)) {
        if (@($group.Group.dllHash | Sort-Object -Unique).Count -ne 1) { throw 'Mismatched DLLs.' }
    }
    $cpu = Get-CimInstance Win32_Processor
    $os = Get-CimInstance Win32_OperatingSystem
    $report = [ordered]@{
        date = Get-Date -Format 'yyyy-MM-dd'
        cpu = $cpu.Name
        physicalCores = $cpu.NumberOfCores
        os = "$($os.Caption) $($os.Version)"
        memoryKiB = $os.TotalVisibleMemorySize
        revision = 'c2e03f26442ab2e4b9e14c3919a85eede2f86d84'
        runs = $runs
    }
    $report | ConvertTo-Json -Depth 10 | Set-Content 'specs/006-integration-cpu-benchmarks/benchmarks.json' -Encoding utf8
} finally {
    Pop-Location
}
