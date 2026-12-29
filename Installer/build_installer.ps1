param(
    [string]$Version = "0.5.0"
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
$gameExe = Join-Path $repoRoot "Builds\65340285Boars\65340285Boars.exe"
$launcherExe = Join-Path $repoRoot "Launcher\GameLauncher.exe"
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

# 4. Compile Inno Setup single-file Windows installer
$issFile = Join-Path $scriptDir "setup.iss"
Write-Output "Compiling installer v$Version using $iscc..."
& $iscc "/DMyAppVersion=$Version" "$issFile"
if ($LASTEXITCODE -ne 0) {
    throw "ISCC.exe failed with exit code $LASTEXITCODE"
}

$outExe = Join-Path $repoRoot "Builds\Installer\65340285_Boars_Setup_v$Version.exe"
if (-not (Test-Path $outExe)) {
    throw "Expected installer not found at $outExe"
}

$sizeMb = [math]::Round((Get-Item $outExe).Length / 1MB, 2)
Write-Output "SUCCESS! Built installer: $outExe ($sizeMb MB)"
