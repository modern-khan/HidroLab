$ErrorActionPreference = 'Stop'
$project = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$buildRoot = [IO.Path]::GetFullPath((Join-Path $project 'build'))
$snapshot = Join-Path $buildRoot ('staged-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($snapshot) | Out-Null
try {
    $prefix = $snapshot.Replace('\','/') + '/'
    & git -C $project checkout-index --all "--prefix=$prefix"
    if ($LASTEXITCODE -ne 0) { throw 'Staged kaynaklar okunamadı.' }
    & (Join-Path $snapshot 'kaynak/build.ps1')
    $pilot = @{}
    $csv = Join-Path $project 'pilot/olcum.csv'
    $facility = Join-Path $project 'pilot/tesis.sera'
    if ((Test-Path -LiteralPath $csv) -or (Test-Path -LiteralPath $facility)) {
        $pilot = @{PilotCsv=$csv; PilotScenario=$facility}
    }
    & (Join-Path $snapshot 'kaynak/build_tests.ps1') @pilot
    $card = Get-ChildItem -LiteralPath (Join-Path $snapshot 'Windows') -Filter 'Model-karti.txt' -File -Recurse | Select-Object -First 1
    Copy-Item -LiteralPath $card.FullName -Destination (Join-Path $buildRoot 'Son-commit-model-karti.txt') -Force
} finally {
    $target = (Resolve-Path -LiteralPath $snapshot).Path
    if ([IO.Path]::GetDirectoryName($target) -eq $buildRoot -and [IO.Path]::GetFileName($target) -match '^staged-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}
