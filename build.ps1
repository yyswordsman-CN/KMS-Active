param(
    [ValidateSet('win-x64','win-arm64')]
    [string]$Runtime = 'win-x64',
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'
$Project = Join-Path $PSScriptRoot 'src/VolumeActivationConsole/VolumeActivationConsole.csproj'
$Output = Join-Path $PSScriptRoot "artifacts/$Runtime"

if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }
New-Item $Output -ItemType Directory -Force | Out-Null

$SelfContained = if ($FrameworkDependent) { 'false' } else { 'true' }

dotnet restore $Project -r $Runtime
dotnet publish $Project -c Release -r $Runtime --self-contained $SelfContained `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o $Output

$Zip = Join-Path $PSScriptRoot "artifacts/VolumeActivationConsole-$Runtime.zip"
if (Test-Path $Zip) { Remove-Item $Zip -Force }
Compress-Archive -Path "$Output/*" -DestinationPath $Zip -CompressionLevel Optimal
Write-Host "Built: $Zip"
