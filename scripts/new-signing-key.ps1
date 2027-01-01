#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$folder = "$root/.signing"
$key = "$folder/TinyAsr.snk"
$public = "$root/packaging/TinyAsr.pub"
if ((Test-Path $key) -or (Test-Path $public)) { throw 'An existing signing identity must be preserved.' }
git -C $root check-ignore -q -- .signing/TinyAsr.snk
if ($LASTEXITCODE -ne 0) { throw 'The signing key path must be ignored by Git.' }
$sn = Get-ChildItem "${env:ProgramFiles(x86)}/Microsoft SDKs/Windows/v10.0A/bin" -Filter sn.exe -Recurse |
    Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending | Select-Object -First 1
if (!$sn) { throw 'Install Windows SDK .NET Framework tools to use sn.exe.' }
$null = [IO.Directory]::CreateDirectory($folder)
$acl = Get-Acl -LiteralPath $folder
$acl.SetAccessRuleProtection($true, $false)
$owner = [Security.Principal.WindowsIdentity]::GetCurrent().User
$rule = [Security.AccessControl.FileSystemAccessRule]::new($owner, 'FullControl',
    'ContainerInherit, ObjectInherit', 'None', 'Allow')
$acl.SetAccessRule($rule)
Set-Acl -LiteralPath $folder -AclObject $acl
& $sn.FullName -k 3072 $key
if ($LASTEXITCODE -ne 0) { throw 'Key generation failed.' }
& $sn.FullName -p $key $public
if ($LASTEXITCODE -ne 0) { throw 'Public key extraction failed.' }
[IO.File]::WriteAllText("$public.hex", [Convert]::ToHexString([IO.File]::ReadAllBytes($public)))
$created = [DateTime]::UtcNow.Date
$record = [ordered]@{
    createdUtc = $created.ToString('yyyy-MM-dd')
    reviewByUtc = $created.AddYears(10).ToString('yyyy-MM-dd')
    publicKeySha256 = (Get-FileHash $public).Hash
}
$record | ConvertTo-Json | Set-Content "$root/packaging/signing.json" -Encoding utf8
& $sn.FullName -t $public
