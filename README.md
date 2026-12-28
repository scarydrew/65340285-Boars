# 65,340,285 Boars

> *One peasant. Bare fists. An endless sea of 65,340,285 wild boars.*

![Starter Camp & Grand Frontier](docs/screenshots/02_starter_camp_upgraded.png)

An incremental 3D action-RPG and camp-builder inspired by classic fantasy MMOs and clearing-style incremental games, built in **Unity 6 (6000.7.1f1 URP)**.

Start unarmored in a tiny forest clearing with a tent and a campfire. Punch boars, chop trees, smash rocks, haul carcasses through your camp's meat processor, unlock massive carrying & clearing breakthroughs, spec into 4 class talent trees, forge visible 3D armor and legendary weapons, and clear the entire **2.84 km × 2.84 km Grand Frontier**.

---

## Screenshots

| Title Screen | Dense Frontier & Mixed Stylized Forest |
|---|---|
| ![Title Screen](docs/screenshots/01_title_screen.png) | ![Grand Frontier Forest](docs/screenshots/03_grand_frontier_forest.png) |

| `[G]` Golden Spirit Wisp Tracker | Stormguard Stone Border Wall |
|---|---|
| ![Golden Spirit Wisp](docs/screenshots/04_golden_wisp_tracker.png) | ![Stormguard Stone Border Wall](docs/screenshots/05_frontier_stone_wall.png) |

| Classic RPG 3D Paperdoll Inventory (`[I]`) |
|---|
| ![Paperdoll Inventory](docs/screenshots/06_inventory_paperdoll.png) |

---

## What's New in [`v0.4.0`](https://github.com/scarydrew/65340285-Boars/releases/tag/v0.4.0)

- **2.84 km Grand Frontier & 5-Tier Herd Evolution:** 1,000,000 finite physical boars that evolve automatically across 5 tiers (`1×` → `100×`) toward 65,000,000, enclosed by a continuous **Stormguard Stone Border Wall**.
- **`[G]` Hunter's Boar-Sense Horn:** 9-rank Camp upgrade (`180s` down to `20s` CD) launching a glowing **Golden Spirit Wisp** 15m in the exact direction of the nearest remaining boar.
- **Magnetic Satchel Charm & Fixed Wide Scoop:** 8-rank passive auto-collect magnet (up to 24m) plus fixed multi-pickup `[E]` sweeping for meat piles and drops.
- **3-Way Forest, 4-Way Rocks & Camp Polish:** Randomized stylized trees & boulders, **Golden Boar Shrine**, lamp-free medieval benches, corrected weapon/armor models, and `2.5s` Hearthstone cast bar.
- **Major Performance, Save Backup & Launcher Upgrades:** Pooled no-clip world drops, atomic rolling `.bak` save protection, expanded Dev Tools, and automatic update enforcement in the Desktop Launcher.

*See [CHANGELOG.md](CHANGELOG.md) for the complete version history and detailed release notes.*

---

## Download & Install (Windows 10 / 11 — 64-bit)

No Unity or extra runtimes required—the installer bundles **both the Game Launcher and 65,340,285 Boars** in a single download!

### Quick Install Steps
1. **Download the Installer:**
   - Go to the **[Latest Release Page](https://github.com/scarydrew/65340285-Boars/releases/latest)** and download **`65340285_Boars_Setup_v0.4.0.exe`**.
   - *(Direct link: [65340285_Boars_Setup_v0.4.0.exe](https://github.com/scarydrew/65340285-Boars/releases/download/v0.4.0/65340285_Boars_Setup_v0.4.0.exe))*
2. **Run the Setup Wizard:**
   - Double-click **`65340285_Boars_Setup_v0.4.0.exe`**.
   - **Windows SmartScreen Notice:** Because this is an indie hobby project without a paid code-signing certificate, Windows Defender SmartScreen may display *"Windows protected your PC"*. Click **More info** → **Run anyway** to launch the installer.
3. **Follow the Wizard:**
   - Installs cleanly into `C:\Games\65340285 Boars` by default (customizable in the wizard).
   - Creates a **Start Menu** shortcut and an optional **Desktop** shortcut for the **65,340,285 Boars Launcher**.
4. **Play!**
   - Launch **65,340,285 Boars** from your Desktop or Start Menu to open the **Scarydrew Studio Game Launcher**, then click **Play**.
   - To uninstall anytime, use **Windows Settings → Installed Apps** (or the Start Menu uninstaller). Your save files are stored safely in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\65,340,285 Boars`.

### Built-In Auto-Updates (In the Launcher!)
The **Scarydrew Studio Game Launcher** automatically checks GitHub Releases on startup and before launching the game:
- When a new version drops, an update banner appears with a one-click **Download & Install** button and live progress bar, and clicking **Play** reminds you if an update is required.
- Updating downloads the latest Setup installer directly from GitHub, upgrades your game & Launcher in-place, and keeps all 3 of your save slots safely intact!

---

## Core Gameplay Loop

1. **Gather & Hunt:** Punch boars, fell trees, and shatter boulders across the seamless `2.84 km` Grand Frontier as the boar herd evolves through 5 tiers.
2. **Haul & Process:** Pick up boar carcasses (`[E]`) or vacuum them with the **Magnetic Satchel Charm**, grind them in the Camp Meat Processor, and sweep the ground meat pile into the Camp Storage Chest (upgradable with **Warp-to-Bag Backpacks** and **Bulk Deposit All**).
3. **Expand Starter Camp (`[E]` at Tent):** Build and upgrade the **Camp Work Table**, **Weapon Smithy**, **Armor Forge**, **Jeweler's Bench**, **Wayfarer's Hearthstone**, **Hunter's Boar-Sense Horn**, **Golden Boar Shrine**, and carrying breakthroughs.
4. **Power Up Anywhere (`[U]` / `[I]` / `[M]` / `[H]` / `[G]`):**
   - **`[U]` / `[K]`:** Character Upgrades & 4-Class Tier-Gated Ability Trees.
   - **`[I]` / `[B]`:** Classic RPG Paperdoll Inventory with live 3D hero preview and 10 equipment slots.
   - **`[M]`:** Interactive World Map tracking cleared frontier regions.
   - **`[H]`:** Wayfarer's Hearthstone (`2.5s` channel recall back to Starter Camp).
   - **`[G]`:** Hunter's Boar-Sense Horn (launches a Golden Spirit Wisp toward the nearest remaining boar).

---

## Controls

| Input | Action |
|---|---|
| `W A S D` / `Shift` / `Space` | Move / Sprint / Jump (leap over dense boar herds) |
| `Left Click` or `F` | Punch / Swing active weapon or tool |
| `E` | Interact / Pick up / Wide Scoop / Deposit |
| `Q` or `Right Click` | Toss carried item |
| `1` `2` `3` `4` | Hotbar: Fists / Wood Axe / Mining Pick / Weapon |
| `U` or `K` | Character Upgrades & Class Ability Trees |
| `I` or `B` | Inventory, Stats & 3D Paperdoll Equipment |
| `M` | World Map |
| `H` | Wayfarer's Hearthstone (`2.5s` Camp Recall) |
| `G` | Hunter's Boar-Sense Horn (Golden Spirit Wisp Tracker) |
| `Esc` | Close active menu / Toggle Pause Menu |
| `F1` or `` ` `` | Developer Tools Console |

---

## Building the Installer (Developers)

1. Build the Windows standalone player in Unity to `Builds/65340285Boars/65340285Boars.exe`.
2. Ensure [Inno Setup 6](https://jrsoftware.org/isinfo.php) is installed (`winget install --id JRSoftware.InnoSetup --scope user`).
3. Run:
   ```powershell
   .\Installer\build_installer.ps1 -Version "0.4.0"
   ```
   Outputs `Builds/Installer/65340285_Boars_Setup_v0.4.0.exe` ready to attach to a GitHub Release.

---

## Tech Stack

- **Engine:** Unity `6000.7.1f1` (Universal Render Pipeline)
- **UI:** Unity UI Toolkit (`PanelRenderer`, UXML/USS)
- **Camera & Input:** Cinemachine 3.x + Unity Input System
- **Persistence:** 3 independent save slots with sparse bitset registries, Schema v2, and atomic `.bak` backups
- **Launcher & Packaging:** Native WPF Desktop Launcher (`Launcher/`) with live GitHub update checking + Inno Setup 6 single-file Windows installer (`Installer/`)

---

## Tracking Upcoming Ideas, Tweaks & Bugs

Upcoming ideas, balance adjustments, visual tweaks, and bugs are tracked in **[GitHub Issues](https://github.com/scarydrew/65340285-Boars/issues)**. Use the built-in Issue templates (*Idea / Tweak* or *Bug Report*) to log items anytime!
