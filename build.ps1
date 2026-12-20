param([switch]$Test,[switch]$Installer)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $env:AVALONIA_TELEMETRY_OPTOUT='1'
    if ($Test) {
        dotnet run --project tests/Klarion.Tests.csproj -c Release
        if ($LASTEXITCODE) {throw 'Application tests failed.'}
    }
    dotnet publish Klarion.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o build/win-x64
    if ($LASTEXITCODE) {throw 'Publishing failed.'}
    New-Item -ItemType Directory -Force -Path dist | Out-Null
    Copy-Item -LiteralPath build/win-x64/Klarion.exe -Destination dist/Klarion.exe
    if ($Installer) { & ./installer/build-setup.ps1 -Test:$Test }
} finally {
    Pop-Location
}
