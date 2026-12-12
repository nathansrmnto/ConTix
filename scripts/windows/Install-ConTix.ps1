$ErrorActionPreference = 'Stop'

$executable = Join-Path $PSScriptRoot 'ConTix.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
    throw 'ConTix.exe was not found. Extract the complete release ZIP before running the installer.'
}

$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\ConTix'
New-Item -ItemType Directory -Path $installDirectory -Force | Out-Null
Copy-Item -Path (Join-Path $PSScriptRoot '*') -Destination $installDirectory -Recurse -Force

$programsDirectory = [Environment]::GetFolderPath('Programs')
$shortcutPath = Join-Path $programsDirectory 'ConTix.lnk'
$runScript = Join-Path $installDirectory 'Run-ConTix.ps1'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
$shortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$runScript`""
$shortcut.WorkingDirectory = $installDirectory
$shortcut.IconLocation = "$installDirectory\ConTix.exe,0"
$shortcut.Save()

Write-Host "ConTix installed to $installDirectory"
Write-Host 'Launch ConTix from the Start Menu. See README-INSTALL.txt for database setup.'
