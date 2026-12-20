param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $nsis = Join-Path $root 'build\nsis-3.13\Bin\makensis.exe'
    if (!(Test-Path -LiteralPath $nsis)) {
        $archive = Join-Path $root 'build\nsis-3.13.zip'
        $expected = 'BA63DFFC4410EE89193E1CB5A41989991BD77C61068DA17E3156D136B7B0B3D8'
        if (!(Test-Path -LiteralPath $archive) -or (Get-FileHash -LiteralPath $archive).Hash -ne $expected) {
            Invoke-WebRequest -Uri 'https://sourceforge.net/projects/nsis/files/NSIS%203/3.13/nsis-3.13.zip/download' -UserAgent 'Wget/1.21.4' -OutFile $archive
        }
        if ((Get-FileHash -LiteralPath $archive).Hash -ne $expected) { throw 'Invalid NSIS compiler download.' }
        Expand-Archive -LiteralPath $archive -DestinationPath (Join-Path $root 'build')
    }

    function Invoke-KlarionCompiler([string[]]$Options) {
        & $nsis /V2 /WX @Options .\installer\Klarion.nsi
        if ($LASTEXITCODE) { throw 'Klarion installer compilation failed.' }
    }

    function Invoke-KlarionSetupTest([string]$Exe) {
        $process = Start-Process -FilePath $Exe -WindowStyle Hidden -ArgumentList '/S' -Wait -PassThru
        if ($process.ExitCode) { throw "Installer test failed for $Exe with exit code $($process.ExitCode)" }
    }

    if ($Test) {
        $shell = New-Object -ComObject WScript.Shell
        foreach ($optIn in @($false, $true)) {
            $id = 'setup-' + [Guid]::NewGuid().ToString('N')
            $dir = Join-Path $root "build\$id"
            $notes = Join-Path $dir 'Notes'
            $target = Join-Path $dir 'Programs\Klarion'
            $key = "HKCU:\Software\KlarionTest-$id"
            $options = @("/DTEST_ID=$id", "/DTEST_DIR=$dir")
            if ($optIn) { $options += '/DTEST_OPT_IN' }
            New-Item -ItemType Directory -Path $notes | Out-Null
            $samples = @('library.json','library.json.bak','library.json.damaged','library.json.tmp')
            foreach ($name in ($samples + 'unrelated.txt')) {
                Set-Content -LiteralPath (Join-Path $notes $name) -Value 'sample'
            }
            Invoke-KlarionCompiler $options
            $setup = Join-Path $dir 'Klarion-Test.exe'
            Invoke-KlarionSetupTest $setup
            Invoke-KlarionSetupTest $setup
            $installed = Join-Path $target 'Klarion.exe'
            if ((Get-FileHash -LiteralPath $installed).Hash -ne (Get-FileHash .\dist\Klarion.exe).Hash) {
                throw 'Installed executable differs from the app.'
            }
            if ((Get-ItemProperty -LiteralPath $key).DisplayName -ne 'Klarion 2') { throw 'Missing uninstall registration.' }
            foreach ($link in 'Menu.lnk','Desktop.lnk') {
                $path = Join-Path $dir $link
                $expected = $link -eq 'Menu.lnk' -or $optIn
                if ((Test-Path -LiteralPath $path) -ne $expected) { throw "Unexpected shortcut state for $link" }
                if ($expected -and $shell.CreateShortcut($path).TargetPath -ne $installed) { throw "Incorrect $link target" }
            }
            Invoke-KlarionSetupTest (Join-Path $target 'Uninstall.exe')
            foreach ($removed in @($installed, $key, "$dir\Menu.lnk", "$dir\Desktop.lnk", "$target\Uninstall.exe")) {
                if (Test-Path -LiteralPath $removed) { throw "Uninstall left $removed behind." }
            }
            foreach ($name in $samples) {
                if ((Test-Path -LiteralPath (Join-Path $notes $name)) -eq $optIn) { throw "Wrong retention for $name" }
            }
            if (!(Test-Path -LiteralPath "$notes\unrelated.txt")) { throw 'Unexpected deletion of unrelated data.' }
            Write-Host "PASS  Isolated install, upgrade, shortcuts and uninstall (desktop shortcut and data deletion selected = $optIn)"
        }
    }
    Invoke-KlarionCompiler
    Write-Host "Built $root\dist\Klarion-Setup.exe"
} finally {
    Pop-Location
}
