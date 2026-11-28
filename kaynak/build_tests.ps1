param([string]$AppPath = (Join-Path $PSScriptRoot '../Windows/HidroLab.exe'))
$ErrorActionPreference = 'Stop'
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (!(Test-Path -LiteralPath $compilerPath)) { $compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe' }
$release = (Resolve-Path -LiteralPath $AppPath).Path
$testDir = Join-Path ([IO.Path]::GetTempPath()) ('HidroLab-tests-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($testDir) | Out-Null
$testedApp = Join-Path $testDir 'HidroLab.exe'
$runner = Join-Path $testDir 'HidroLabTests.exe'
try {
    Copy-Item -LiteralPath $release -Destination $testedApp
    & $compilerPath /nologo /target:exe /codepage:65001 /platform:anycpu /r:System.Web.Extensions.dll "/r:$testedApp" "/out:$runner" (Join-Path $PSScriptRoot 'HidroLabTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Testler derlenemedi.' }
    & $runner
    if ($LASTEXITCODE -ne 0) { throw 'Bilimsel testlerde başarısız kontrol var.' }
} finally {
    foreach ($file in @($runner,$testedApp)) { if ([IO.File]::Exists($file)) { [IO.File]::Delete($file) } }
    [IO.Directory]::Delete($testDir)
}
