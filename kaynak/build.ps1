param(
    [string]$OutDir
)
$ErrorActionPreference = 'Stop'
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (!(Test-Path -LiteralPath $compilerPath)) {
    $compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe'
}
Push-Location $PSScriptRoot
$versionSource = Join-Path ([IO.Path]::GetTempPath()) ('HidroLab-version-' + [guid]::NewGuid().ToString('N') + '.cs')
try {
    foreach ($req in @('assets/catalog.json','assets/daily-weather.gz','catalog.schema.json','assets/lettuce-nft.png','assets/lettuce-dwc.png','assets/lettuce-drip.png','../Karsilastirma.txt','../METHODS.md','../LICENSE','../NOTICE.txt')) {
        if (!(Test-Path -LiteralPath $req)) { throw "Eksik zorunlu dosya: $req" }
    }
    $json = Get-Content -LiteralPath 'assets/catalog.json' -Raw -Encoding utf8
    if (Get-Command Test-Json -ErrorAction SilentlyContinue) {
        if (!(Test-Json -Json $json -SchemaFile (Resolve-Path 'catalog.schema.json').Path)) { throw 'Katalog şeması geçersiz.' }
    }
    $catalog = $json | ConvertFrom-Json
    $version = [version]($catalog.modelVersion + '.' + $catalog.dataVersion)
    [IO.File]::WriteAllText($versionSource, ('using System.Reflection; [assembly: AssemblyVersion("{0}")] [assembly: AssemblyFileVersion("{0}")]' -f $version))
    if (!$OutDir) { $OutDir = "../Windows/$version" }
    [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)) | Out-Null
    $outExe = Join-Path $OutDir 'HidroLab.exe'
    $resources = @(Get-ChildItem -Path assets -File | Where-Object Extension -in '.png','.json','.gz' | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name })
    $sourceFiles = @(Get-ChildItem -LiteralPath . -Filter '*.cs' -File | Where-Object Name -ne 'HidroLabTests.cs' | Sort-Object Name | ForEach-Object FullName)
    & $compilerPath /nologo /target:winexe /optimize+ /codepage:65001 /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /resource:../Karsilastirma.txt,Karsilastirma.txt /resource:../METHODS.md,METHODS.md /resource:../LICENSE,LICENSE /resource:../NOTICE.txt,NOTICE.txt /out:$outExe @resources @sourceFiles $versionSource
    if ($LASTEXITCODE -ne 0) { throw 'HidroLab derlenemedi.' }
    Write-Host "Derleme tamamlandı: $outExe"
} finally { [IO.File]::Delete($versionSource); Pop-Location }
