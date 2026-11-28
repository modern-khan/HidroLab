param(
    [string]$OutDir = "../Windows"
)
$ErrorActionPreference = 'Stop'
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (!(Test-Path -LiteralPath $compilerPath)) {
    $compilerPath = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe'
}
Push-Location $PSScriptRoot
try {
    foreach ($req in @('assets/profiles.json','assets/harvest.json','assets/lettuce-nft.png','assets/lettuce-dwc.png','assets/lettuce-drip.png','../Karsilastirma.txt','../METHODS.md')) {
        if (!(Test-Path -LiteralPath $req)) { throw "Eksik zorunlu dosya: $req" }
    }
    [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)) | Out-Null
    $outExe = Join-Path $OutDir 'HidroLab.exe'
    $resources = @(Get-ChildItem -Path assets -File | Where-Object Extension -in '.png','.json' | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name })
    & $compilerPath /nologo /target:winexe /optimize+ /codepage:65001 /platform:anycpu /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /resource:../Karsilastirma.txt,Karsilastirma.txt /resource:../METHODS.md,METHODS.md /out:$outExe @resources Model.cs MainForm.cs StudioModel.cs Greenhouse.cs HouseView.cs Harvest.cs HarvestView.cs StudioForm.cs Program.cs
    if ($LASTEXITCODE -ne 0) { throw 'HidroLab derlenemedi.' }
    Write-Host "Derleme tamamlandı: $outExe"
} finally { Pop-Location }
