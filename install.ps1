# Publishes a Release build to the installed folder the auto-start shortcut points at, then restarts it in the tray.
$dest = "$env:LOCALAPPDATA\EpicScreenshots"
Get-Process EpicScreenshots -ErrorAction SilentlyContinue | Stop-Process # a running exe is locked and can't be overwritten
dotnet publish "$PSScriptRoot\src\EpicScreenshots" -c Release -o $dest
if ($LASTEXITCODE -ne 0) { exit 1 }
Start-Process "$dest\EpicScreenshots.exe" -ArgumentList '--tray'
Write-Host "Installed to $dest"
