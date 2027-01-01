param(
    [string]$Version = "0.6.1"
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot  = Split-Path -Parent $scriptDir

# 1. Locate Inno Setup 6 Compiler (ISCC.exe)
$isccCandidates = @(
    "$env:LocalAppData\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if (-not $iscc) {
    throw "Inno Setup 6 (ISCC.exe) not found! Install it via: winget install --id JRSoftware.InnoSetup --scope user"
}

# 2. Verify standalone game build and launcher exist
$gameDir     = Join-Path $repoRoot "Builds\65340285Boars"
$gameExe     = Join-Path $gameDir "65340285Boars.exe"
$launcherDir = Join-Path $repoRoot "Launcher"
$launcherExe = Join-Path $launcherDir "GameLauncher.exe"
if (-not (Test-Path $gameExe)) { throw "Missing game build at $gameExe. Build the Unity standalone player first." }
if (-not (Test-Path $launcherExe)) { throw "Missing GameLauncher.exe at $launcherExe." }

# 3. Generate a clean fresh-install games.json (zero personal launch history!)
$stagingDir = Join-Path $repoRoot "Temp\InstallerStaging"
New-Item -ItemType Directory -Force -Path $stagingDir | Out-Null
$cleanManifest = @{
    studioName = "Scarydrew Studio"
    games = @(
        @{
            id             = "65340285-boars"
            title          = "65,340,285 Boars"
            subtitle       = "One Peasant. Bare Fists. Clear The Entire Land."
            description    = "An incremental 3D action-RPG & camp-builder set across a seamless 2.84 km stylized Grand Frontier packed with 1,000,000 finite wild boars that evolve across 5 tiers toward 65,340,285. Punch, haul, process, unlock breakthrough carrying & magnet upgrades, track stray boars with a Golden Spirit Wisp, spec into 4 class talent trees, forge sculpted armor & legendary weapons, and clear the entire realm."
            version        = "v$Version"
            engine         = "Unity 6 · Stylized 3D"
            executablePath = "..\Builds\65340285Boars\65340285Boars.exe"
            coverImagePath = "Covers\65340285_boars.png"
            projectFolder  = ".."
            saveFolder     = "%USERPROFILE%\AppData\LocalLow\DefaultCompany\65,340,285 Boars"
            githubRepo     = "scarydrew/65340285-Boars"
            launchArgs     = ""
            launchCount    = 0
            lastPlayed     = ""
        }
    )
} | ConvertTo-Json -Depth 5 -Compress

$stagedJson = Join-Path $stagingDir "games.json"
[System.IO.File]::WriteAllText($stagedJson, $cleanManifest, (New-Object System.Text.UTF8Encoding $false))

# 4. Compile Inno Setup single-file Windows installer (for first-time installs)
$issFile = Join-Path $scriptDir "setup.iss"
Write-Output "Compiling first-time Setup installer v$Version using $iscc..."
& $iscc "/DMyAppVersion=$Version" "$issFile"
if ($LASTEXITCODE -ne 0) {
    throw "ISCC.exe failed with exit code $LASTEXITCODE"
}

$outDir = Join-Path $repoRoot "Builds\Installer"
$outExe = Join-Path $outDir "65340285_Boars_Setup_v$Version.exe"
if (-not (Test-Path $outExe)) {
    throw "Expected installer not found at $outExe"
}
$exeMb = [math]::Round((Get-Item $outExe).Length / 1MB, 2)
Write-Output "Built Setup Installer: $outExe ($exeMb MB)"

# 5. Build clean In-Launcher Update ZIP (for zero-wizard in-place Launcher updates!)
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$zipStage = Join-Path $repoRoot "Temp\UpdateZipStaging"
if (Test-Path $zipStage) { Remove-Item -Recurse -Force $zipStage }
$zipGameDst     = Join-Path $zipStage "Builds\65340285Boars"
$zipLauncherDst = Join-Path $zipStage "Launcher"
New-Item -ItemType Directory -Force -Path $zipGameDst, $zipLauncherDst | Out-Null

# Copy game build excluding debug / BackUpThisFolder / DoNotShip / *.pdb
robocopy "$gameDir" "$zipGameDst" /E /XD "*_BackUpThisFolder*" "*_DoNotShip*" /XF "*.pdb" /NFL /NDL /NJH /NJS /NC /NS | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy failed copying game build (exit $LASTEXITCODE)" }

# Copy Launcher binary, icon & covers (never games.json so user history stays intact!)
Copy-Item -Force $launcherExe (Join-Path $zipLauncherDst "GameLauncher.exe")
$icoSrc = Join-Path $launcherDir "launcher.ico"
if (Test-Path $icoSrc) { Copy-Item -Force $icoSrc (Join-Path $zipLauncherDst "launcher.ico") }
$coversSrc = Join-Path $launcherDir "Covers"
if (Test-Path $coversSrc) {
    Copy-Item -Recurse -Force $coversSrc (Join-Path $zipLauncherDst "Covers")
}

$outZip = Join-Path $outDir "65340285_Boars_Update_v$Version.zip"
if (Test-Path $outZip) { Remove-Item -Force $outZip }
Write-Output "Creating In-Launcher Update archive: $outZip ..."
[System.IO.Compression.ZipFile]::CreateFromDirectory($zipStage, $outZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Remove-Item -Recurse -Force $zipStage

$zipMb = [math]::Round((Get-Item $outZip).Length / 1MB, 2)
Write-Output "SUCCESS! Built Setup ($exeMb MB) and In-Launcher Update Zip ($zipMb MB)"
