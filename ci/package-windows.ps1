[CmdletBinding()]
param([string]$ReleaseDir, [string]$OutDir, [string]$Tag)

#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$catalog = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $project 'kaynak/assets/catalog.json') | ConvertFrom-Json
$version = [version]($catalog.modelVersion + '.' + $catalog.dataVersion)
$channelPath = Join-Path $PSScriptRoot 'prerelease.json'
$expected = "v$version"
$notesPath = $null
if (Test-Path -LiteralPath $channelPath) {
    $channel = Get-Content -Raw -Encoding utf8 -LiteralPath $channelPath | ConvertFrom-Json
    if ($channel.tag -cnotmatch ('^v' + [regex]::Escape($version.ToString()) + '-rc\.[1-9][0-9]*
if (!$ReleaseDir) { $ReleaseDir = Join-Path $project "Windows/$version" }
if (!$OutDir) { $OutDir = Join-Path $project 'Windows' }
$app = (Get-Item -LiteralPath (Join-Path $ReleaseDir 'HidroLab.exe')).FullName
$card = (Get-Item -LiteralPath (Join-Path $ReleaseDir 'Model-karti.txt')).FullName
$hashes = @{
    'HidroLab.exe' = (Get-FileHash -LiteralPath $app -Algorithm SHA256).Hash
    'Model-karti.txt' = (Get-FileHash -LiteralPath $card -Algorithm SHA256).Hash
}
$lines = Get-Content -Encoding utf8 -LiteralPath $card
if ([Reflection.AssemblyName]::GetAssemblyName($app).Version -ne $version -or
    $lines -cnotcontains "Model $($catalog.modelVersion) · Veri $($catalog.dataVersion) · EXE $version" -or
    $lines -cnotcontains "Çalıştırılan EXE SHA256 $($hashes['HidroLab.exe'])") { throw 'Katalog, uygulama ve model kartı aynı derlemeye ait olmalı.' }
if (!($lines -cmatch '^Temel v6 kontrolleri [1-9][0-9]* geçti$') -or
    !($lines -cmatch '^Ek kontroller [1-9][0-9]* geçti / 0 başarısız$') -or
    $lines -ccontains '2. Saha doğrulaması (kontrol başarısız)') { throw 'Model kartında başarılı bir tam test çalıştırması bulunamadı.' }

$output = [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)).FullName
$name = "HidroLab-$($Tag.Substring(1))-Windows.zip"
$bundle = Join-Path $output $name
$temp = Join-Path $output ([guid]::NewGuid().ToString('N') + '.zip')
try {
    $inputs = @($app, $card)
    if ($notesPath) {
        $inputs += $notesPath
        $hashes['PRE-RELEASE.md'] = (Get-FileHash -LiteralPath $notesPath -Algorithm SHA256).Hash
    }
    Compress-Archive -LiteralPath $inputs -DestinationPath $temp -CompressionLevel Optimal
    $zip = [IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if ($zip.Entries.Count -ne $hashes.Count) { throw 'ZIP beklenmeyen dosyalar içeriyor.' }
        foreach ($file in $hashes.Keys) {
            $entry = $zip.GetEntry($file)
            if (!$entry) { throw "ZIP içinde $file eksik." }
            $stream = $entry.Open()
            try {
                if ((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $hashes[$file]) { throw "$file paketleme sırasında değişti." }
            } finally { $stream.Dispose() }
        }
    } finally { $zip.Dispose() }
    $digest = (Get-FileHash -LiteralPath $temp -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$temp.sha256", "$digest  $name`n", [Text.Encoding]::ASCII)
    # Serialize the two replacements if local builds target the same release directory.
    $lock = [IO.FileStream]::new("$bundle.lock", [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None, 1, [IO.FileOptions]::DeleteOnClose)
    try {
        if (![IO.File]::Exists($bundle) -or (Get-FileHash -LiteralPath $bundle -Algorithm SHA256).Hash -ne $digest) {
            [IO.File]::Move($temp, $bundle, $true)
        }
        [IO.File]::Move("$temp.sha256", "$bundle.sha256", $true)
    } finally { $lock.Dispose() }
} finally {
    [IO.File]::Delete($temp)
    [IO.File]::Delete("$temp.sha256")
}
Write-Output "Windows sürüm paketi hazır · $bundle"
)) { throw 'Ön sürüm etiketi katalog sürümüyle eşleşmiyor.' }
    $expected = $channel.tag
    $notesPath = (Get-Item -LiteralPath (Join-Path $project 'PRE-RELEASE.md')).FullName
}
if ($Tag -and $Tag -cne $expected) { throw "Sürüm etiketi katalog/dağıtım kanalıyla eşleşmiyor. Beklenen: $expected." }
if (!$Tag) { $Tag = $expected }
if (!$ReleaseDir) { $ReleaseDir = Join-Path $project "Windows/$version" }
if (!$OutDir) { $OutDir = Join-Path $project 'Windows' }
$app = (Get-Item -LiteralPath (Join-Path $ReleaseDir 'HidroLab.exe')).FullName
$card = (Get-Item -LiteralPath (Join-Path $ReleaseDir 'Model-karti.txt')).FullName
$hashes = @{
    'HidroLab.exe' = (Get-FileHash -LiteralPath $app -Algorithm SHA256).Hash
    'Model-karti.txt' = (Get-FileHash -LiteralPath $card -Algorithm SHA256).Hash
}
$lines = Get-Content -Encoding utf8 -LiteralPath $card
if ([Reflection.AssemblyName]::GetAssemblyName($app).Version -ne $version -or
    $lines -cnotcontains "Model $($catalog.modelVersion) · Veri $($catalog.dataVersion) · EXE $version" -or
    $lines -cnotcontains "Çalıştırılan EXE SHA256 $($hashes['HidroLab.exe'])") { throw 'Katalog, uygulama ve model kartı aynı derlemeye ait olmalı.' }
if (!($lines -cmatch '^Temel v6 kontrolleri [1-9][0-9]* geçti$') -or
    !($lines -cmatch '^Ek kontroller [1-9][0-9]* geçti / 0 başarısız$') -or
    $lines -ccontains '2. Saha doğrulaması (kontrol başarısız)') { throw 'Model kartında başarılı bir tam test çalıştırması bulunamadı.' }

$output = [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)).FullName
$name = "HidroLab-$version-Windows.zip"
$bundle = Join-Path $output $name
$temp = Join-Path $output ([guid]::NewGuid().ToString('N') + '.zip')
try {
    Compress-Archive -LiteralPath $app,$card -DestinationPath $temp -CompressionLevel Optimal
    $zip = [IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if ($zip.Entries.Count -ne $hashes.Count) { throw 'ZIP beklenmeyen dosyalar içeriyor.' }
        foreach ($file in $hashes.Keys) {
            $entry = $zip.GetEntry($file)
            if (!$entry) { throw "ZIP içinde $file eksik." }
            $stream = $entry.Open()
            try {
                if ((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $hashes[$file]) { throw "$file paketleme sırasında değişti." }
            } finally { $stream.Dispose() }
        }
    } finally { $zip.Dispose() }
    $digest = (Get-FileHash -LiteralPath $temp -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$temp.sha256", "$digest  $name`n", [Text.Encoding]::ASCII)
    # Serialize the two replacements if local builds target the same release directory.
    $lock = [IO.FileStream]::new("$bundle.lock", [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None, 1, [IO.FileOptions]::DeleteOnClose)
    try {
        if (![IO.File]::Exists($bundle) -or (Get-FileHash -LiteralPath $bundle -Algorithm SHA256).Hash -ne $digest) {
            [IO.File]::Move($temp, $bundle, $true)
        }
        [IO.File]::Move("$temp.sha256", "$bundle.sha256", $true)
    } finally { $lock.Dispose() }
} finally {
    [IO.File]::Delete($temp)
    [IO.File]::Delete("$temp.sha256")
}
Write-Output "Windows sürüm paketi hazır · $bundle"
