param(
    [ValidateSet('win-x64','win-arm64')]
    [string]$Runtime = 'win-x64',
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'
$Project = Join-Path $PSScriptRoot 'src/VolumeActivationConsole/VolumeActivationConsole.csproj'
$Output = Join-Path $PSScriptRoot "artifacts/$Runtime"
$Zip = Join-Path $PSScriptRoot "artifacts/VolumeActivationConsole-$Runtime.zip"

if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }
if (Test-Path $Zip) { Remove-Item $Zip -Force }
New-Item $Output -ItemType Directory -Force | Out-Null

$SelfContained = if ($FrameworkDependent) { 'false' } else { 'true' }

dotnet restore $Project -r $Runtime
if ($LASTEXITCODE -ne 0) {
    throw "dotnet restore failed for $Runtime with exit code $LASTEXITCODE."
}

dotnet publish $Project -c Release -r $Runtime --self-contained $SelfContained `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o $Output
if ($LASTEXITCODE -ne 0) {
    if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }
    throw "dotnet publish failed for $Runtime with exit code $LASTEXITCODE."
}

$Executable = Join-Path $Output 'VolumeActivationConsole.exe'
if (-not (Test-Path $Executable -PathType Leaf)) {
    throw "Published executable not found: $Executable"
}

Compress-Archive -Path "$Output/*" -DestinationPath $Zip -CompressionLevel Optimal
Write-Host "Built: $Zip"
