$ErrorActionPreference = "Stop"
$launcherDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exePath = Join-Path $launcherDir "GameLauncher.exe"
$icoPath = Join-Path $launcherDir "launcher.ico"

$desktopDir = [Environment]::GetFolderPath("Desktop")
$lnkPath = Join-Path $desktopDir "Game Launcher.lnk"

$wsh = New-Object -ComObject WScript.Shell
$sc = $wsh.CreateShortcut($lnkPath)
$sc.TargetPath = $exePath
$sc.WorkingDirectory = $launcherDir
$sc.IconLocation = "$icoPath,0"
$sc.Description = "Personal Indie Studio Game Launcher (65,340,285 Boars & future projects)"
$sc.Save()

Write-Output "Created Desktop shortcut: $lnkPath -> $exePath"
