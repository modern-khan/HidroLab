param([string]$AppPath, [string]$PilotCsv, [string]$PilotScenario, [double]$MaxPilotRmse = 1.5,
      [Nullable[int]]$PilotUtcOffsetMinutes, [int]$PilotDelayMinutes=0, [int]$PilotIntervalMinutes=60)
$ErrorActionPreference = 'Stop'
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (!(Test-Path -LiteralPath $compilerPath)) { $compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe' }
$catalog = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'assets/catalog.json') | ConvertFrom-Json
if (!$AppPath) { $AppPath = Join-Path $PSScriptRoot ('../Windows/' + $catalog.modelVersion + '.' + $catalog.dataVersion + '/HidroLab.exe') }
$release = (Resolve-Path -LiteralPath $AppPath).Path
$modelCard = Join-Path ([IO.Path]::GetDirectoryName($release)) 'Model-karti.txt'
if (!$PilotCsv -and !$PilotScenario) {
    $localCsv=Join-Path $PSScriptRoot '../pilot/olcum.csv'
    $localScenario=Join-Path $PSScriptRoot '../pilot/tesis.sera'
    if (Test-Path -LiteralPath $localCsv) { $PilotCsv=$localCsv }
    if (Test-Path -LiteralPath $localScenario) { $PilotScenario=$localScenario }
}
if ([bool]$PilotCsv -ne [bool]$PilotScenario) { throw 'Pilot doğrulaması için birlikte -PilotCsv ve -PilotScenario girin.' }
if ($PilotCsv) { $PilotCsv=(Resolve-Path -LiteralPath $PilotCsv).Path; $PilotScenario=(Resolve-Path -LiteralPath $PilotScenario).Path }
if ($MaxPilotRmse -le 0) { throw 'Pilot RMSE sınırı pozitif olmalı.' }
$testDir = Join-Path ([IO.Path]::GetTempPath()) ('HidroLab-tests-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($testDir) | Out-Null
$testedApp = Join-Path $testDir 'HidroLab.exe'
$runner = Join-Path $testDir 'HidroLabTests.exe'
$foundation = Join-Path $testDir 'FoundationChecks.exe'
try {
    Copy-Item -LiteralPath $release -Destination $testedApp
    & $compilerPath /nologo /target:exe /codepage:65001 /platform:anycpu /r:System.Web.Extensions.dll "/r:$testedApp" "/out:$runner" (Join-Path $PSScriptRoot 'HidroLabTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Testler derlenemedi.' }
    $baseLog = @(& $runner)
    $baseExit = $LASTEXITCODE
    $baseLog | Write-Output
    $baseResult = if ($baseExit -eq 0) { [string]@($baseLog | Where-Object { $_ -match '^OK' }).Count + ' geçti' } else { 'Başarısız' }
    $specs = Join-Path $PSScriptRoot '../tests'
    & $compilerPath /nologo /target:exe /codepage:65001 /platform:anycpu /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$testedApp" "/out:$foundation" (Join-Path $specs 'FoundationChecks.cs') (Join-Path $specs 'CalibrationChecks.cs') (Join-Path $specs 'BioChecks.cs') (Join-Path $specs 'DecisionChecks.cs') (Join-Path $specs 'FungusChecks.cs') (Join-Path $specs 'DesktopChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Katmanlı testler derlenemedi.' }
    # A dash preserves missing optional arguments under Windows PowerShell 5 as well.
    $pilotArg = if ($PilotCsv) { $PilotCsv } else { '-' }
    $scenarioArg = if ($PilotScenario) { $PilotScenario } else { '-' }
    $zoneArg = if ($null -eq $PilotUtcOffsetMinutes) { 'Turkey' } else { [string]$PilotUtcOffsetMinutes }
    & $foundation (Join-Path $specs 'regression-v6.json') $modelCard $baseResult $pilotArg $scenarioArg ($MaxPilotRmse.ToString([Globalization.CultureInfo]::InvariantCulture)) (Get-FileHash -Algorithm SHA256 -LiteralPath $release).Hash $zoneArg $PilotDelayMinutes $PilotIntervalMinutes
    if ($LASTEXITCODE -ne 0 -or $baseExit -ne 0) { throw "Başarısız kontrol var. $modelCard" }
    Write-Output "Model kartı hazır · $modelCard"
} finally {
    foreach ($file in @($runner,$testedApp,$foundation)) { if ([IO.File]::Exists($file)) { [IO.File]::Delete($file) } }
    [IO.Directory]::Delete($testDir)
}
