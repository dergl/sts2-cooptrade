# Builds the mod and uploads it as a GitHub release. The version comes from CoopTrade.json.
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

if (git status --porcelain) { throw "Commit and push your changes first." }
if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) { throw "Close the game first." }

$version = (Get-Content CoopTrade.json -Raw | ConvertFrom-Json).version
$modDir = Join-Path (dotnet msbuild CoopTrade.csproj -getProperty:ModsPath) "CoopTrade"

# A failed asset export only warns, so remove the old pack to be sure the new one exists.
Remove-Item "$modDir\CoopTrade.pck" -ErrorAction SilentlyContinue
dotnet publish CoopTrade.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
if (-not (Test-Path "$modDir\CoopTrade.pck")) { throw "Asset export failed: no CoopTrade.pck." }

$work = Join-Path $env:TEMP "CoopTrade-release-$([guid]::NewGuid())"
$stage = New-Item -ItemType Directory -Force (Join-Path $work "CoopTrade")
Copy-Item "$modDir\CoopTrade.dll", "$modDir\CoopTrade.json", "$modDir\CoopTrade.pck" $stage
$zip = Join-Path $work "CoopTrade-$version.zip"
Compress-Archive -Path $stage -DestinationPath $zip

gh release create $version $zip --target (git rev-parse HEAD) --title "CoopTrade $version" --generate-notes
if ($LASTEXITCODE -ne 0) { throw "Release failed." }
