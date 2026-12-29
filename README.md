# 65,340,285 Boars

> *One peasant. Bare fists. An endless sea of 65,340,285 wild boars.*

![Living Frontier Settlement](docs/screenshots/07_frontier_inn_settlement.png)

An incremental 3D action-RPG and camp-builder inspired by classic fantasy MMOs and clearing-style incremental games, built in **Unity 6 (6000.7.1f1 URP)**.

Start unarmored in a living medieval frontier settlement anchored by a cozy **Frontier Inn** and a roaring campfire. Punch boars, chop trees, smash rocks, haul carcasses through your open-air meat grinder, unlock massive carrying & clearing breakthroughs, spec into 4 class talent trees, forge visible 3D armor, jewelry, and legendary weapons, and clear the entire **2.84 km × 2.84 km Grand Frontier**.

---

## Screenshots

| Title Screen (`v0.5.0`) | Master Jeweler's Atelier |
|---|---|
| ![Title Screen](docs/screenshots/01_title_screen.png) | ![Master Jeweler's Atelier](docs/screenshots/08_jeweler_and_grinder.png) |

| Stylized Warrior & Mixed Forest | Twilight Campfire Spit-Roasted Boar |
|---|---|
| ![Stylized Warrior Hero](docs/screenshots/09_stylized_hero_meadow.png) | ![Twilight Campfire Spit Roast](docs/screenshots/10_twilight_spit_roast.png) |

| `[G]` Golden Spirit Wisp Tracker | Classic RPG 3D Paperdoll Inventory (`[I]`) |
|---|---|
| ![Golden Spirit Wisp](docs/screenshots/04_golden_wisp_tracker.png) | ![Paperdoll Inventory](docs/screenshots/06_inventory_paperdoll.png) |

---

## What's New in [`v0.5.0`](https://github.com/scarydrew/65340285-Boars/releases/tag/v0.5.0)

- **32m Living Frontier Inn & Settlement:** Replaces the starter tent with a half-timbered **Frontier Inn**, floating RPG station signposts, roaring campfire with a spinning **spit-roasted boar & apple**, open-air **Meat Grinder**, and a complete **Master Jeweler's Atelier** (velvet mat, crystals, gold coins, goblet, desk lantern, and freestanding smelting brazier).
- **4K Stylized Warrior Hero & Humanoid Hand IK:** Upgraded hero with 3-hit weapon combos, world-space Hand IK carrying (palms physically cradle logs, stone, meat, and boars), and crisp single-arm alternating punches.
- **132m Opaque Wind-Swaying Grass, Rich Flora & Birds:** Custom zero-overdraw GPU-instanced grass shader, pooled frustum-culled ring streaming, sunlit ferns, wildflowers, mushrooms, grounded boulders, and soaring overhead bird flocks.
- **Smart Meat Grinder Flow:** Processed meat arcs **~5–7m** into a clean open collection pile, and pressing `[E]` while carrying boars near the grinder strictly prioritizes loading the grinder over picking up meat.

*See [CHANGELOG.md](CHANGELOG.md) for the complete version history and detailed release notes.*

---

## Download & Install (Windows 10 / 11 — 64-bit)

No Unity or extra runtimes required—the installer bundles **both the Game Launcher and 65,340,285 Boars** in a single download!

### Quick Install Steps
1. **Download the Installer:**
   - Go to the **[Latest Release Page](https://github.com/scarydrew/65340285-Boars/releases/latest)** and download **`65340285_Boars_Setup_v0.5.0.exe`**.
   - *(Direct link: [65340285_Boars_Setup_v0.5.0.exe](https://github.com/scarydrew/65340285-Boars/releases/download/v0.5.0/65340285_Boars_Setup_v0.5.0.exe))*
2. **Run the Setup Wizard:**
   - Double-click **`65340285_Boars_Setup_v0.5.0.exe`**.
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
   .\Installer\build_installer.ps1 -Version "0.5.0"
   ```
   Outputs `Builds/Installer/65340285_Boars_Setup_v0.5.0.exe` ready to attach to a GitHub Release.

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
