param([string]$OutDir = 'build/screenshots')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$catalog = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $root 'kaynak/assets/catalog.json') | ConvertFrom-Json
$version = $catalog.modelVersion + '.' + $catalog.dataVersion
$app = (Resolve-Path -LiteralPath (Join-Path $root "Windows/$version/HidroLab.exe")).Path
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe' }
$target = [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)).FullName
$temp = Join-Path ([IO.Path]::GetTempPath()) ('hidrolab-capture-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($temp) | Out-Null
try {
    $copy = Join-Path $temp 'HidroLab.exe'
    Copy-Item -LiteralPath $app -Destination $copy
    $runner = Join-Path $temp 'Capture.exe'
    & $compiler /nologo /target:exe /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll "/r:$copy" "/out:$runner" (Join-Path $PSScriptRoot 'CaptureScreenshots.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Ekran görüntüsü aracı derlenemedi.' }
    & $runner $target
    if ($LASTEXITCODE -ne 0) { throw 'Ekran görüntüleri üretilemedi.' }
    $names = @('sera-plani.png','iklim-enerji.png','hasat-plani.png','ekonomi.png','biyofizik.png')
    Add-Type -AssemblyName System.Drawing
    foreach ($name in $names) {
        $path = Join-Path $target $name
        $image = [System.Drawing.Bitmap]::new($path)
        try {
            if ($image.Width -lt 1000 -or $image.Height -lt 650 -or (Get-Item -LiteralPath $path).Length -lt 10000) { throw "Eksik render: $name" }
        } finally { $image.Dispose() }
    }
    $commit = (git -C $root rev-parse HEAD).Trim()
    @("HidroLab $version", "Source commit: $commit", "EXE SHA256: $((Get-FileHash -LiteralPath $app -Algorithm SHA256).Hash)", 'Actual WinForms client-area rendering (DrawToBitmap), synthetic example scenarios, not field data.', 'Five PNG views; default Ankara plant scenario except experimental biophysics view.') | Set-Content -Encoding utf8 -LiteralPath (Join-Path $target 'README.txt')
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
