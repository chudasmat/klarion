param([switch]$Test, [switch]$TestOnly, [switch]$Package, [switch]$Installer)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if ($TestOnly -and ($Package -or $Installer)) { throw 'Packaging requires a fresh build.' }
    $framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    $options = @('/nologo', '/optimize+', '/platform:anycpu', '/utf8output', '/codepage:65001',
        "/lib:$framework\WPF", '/r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll',
        '/r:System.Runtime.Serialization.dll,System.Windows.Forms.dll,System.Drawing.dll', '/win32manifest:app.manifest')
    New-Item -ItemType Directory -Path build -Force | Out-Null
    & $compiler @options /out:build\MakeIcon.exe tools\MakeIcon.cs
    if ($LASTEXITCODE) { throw 'Icon compiler failed.' }
    & .\build\MakeIcon.exe
    if ($LASTEXITCODE) { throw 'Icon rendering failed.' }
    # WPF resolves pack URIs against the entry assembly's .g.resources stream.
    $writer = [System.Resources.ResourceWriter]::new((Join-Path $PSScriptRoot 'build\Fonts.resources'))
    try {
        $fontFiles = @('Oswald-Medium.ttf', 'Oswald-SemiBold.ttf', 'Oswald-OFL.txt',
            'InstrumentSans-Regular.ttf', 'InstrumentSans-SemiBold.ttf', 'InstrumentSans-OFL.txt',
            'Vollkorn-Regular.ttf', 'Vollkorn-OFL.txt')
        foreach ($name in $fontFiles) {
            $file = Get-Item -LiteralPath (Join-Path fonts $name)
            $writer.AddResource('fonts/' + $file.Name.ToLowerInvariant(), $file.OpenRead(), $true)
        }
    } finally {
        $writer.Dispose()
    }
    $options += @('/win32icon:build\Klarion.ico','/resource:src\Theme.xaml,Theme.xaml',
        '/resource:build\Klarion.ico,Klarion.ico')
    if (!$TestOnly) {
        New-Item -ItemType Directory -Path dist -Force | Out-Null
        & $compiler @options /resource:build\Fonts.resources,Klarion.g.resources /target:winexe /out:dist\Klarion.exe src\*.cs
        if ($LASTEXITCODE) { throw 'App build failed.' }
        Write-Host "Built $PSScriptRoot\dist\Klarion.exe"
    }
    if ($Test -or $TestOnly) {
        & $compiler @options /resource:build\Fonts.resources,Tests.g.resources /target:exe /main:Klarion.Tests /out:build\Tests.exe src\*.cs tests\*.cs
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        & .\build\Tests.exe
        if ($LASTEXITCODE) { throw 'Tests failed.' }
    }
    if ($Package) {
        # Only ship the standalone app. User libraries and build folders are never inputs.
        $zip = Join-Path $PSScriptRoot 'dist\Klarion-Windows.zip'
        Compress-Archive -LiteralPath .\dist\Klarion.exe -DestinationPath $zip -Force
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
        try {
            if ($archive.Entries.Count -ne 1 -or $archive.Entries[0].FullName -cne 'Klarion.exe') {
                throw 'Unexpected files in release package.'
            }
            $stream = $archive.Entries[0].Open()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath .\dist\Klarion.exe).Hash) {
                    throw 'The packaged app differs from the build.'
                }
            } finally { $stream.Dispose() }
            Write-Host "Verified $zip contains only the built Klarion.exe"
        } finally { $archive.Dispose() }
    }
    if ($Installer) {
        & .\installer\build-setup.ps1 -Test:$Test
    }
} finally {
    Pop-Location
}
