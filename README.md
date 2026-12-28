# 65,340,285 Boars

> *One peasant. Bare fists. An endless sea of 65,340,285 wild boars.*

An incremental 3D action-RPG and camp-builder inspired by classic fantasy MMOs and clearing-style incremental games, built in **Unity 6 (6000.7.1f1 URP)**.

Start unarmored in a tiny forest clearing with a tent and a campfire. Punch boars, chop trees, smash rocks, haul carcasses through your camp's meat processor, unlock massive carrying & clearing breakthroughs, spec into 4 class talent trees, forge visible 3D armor and legendary weapons, and clear the entire frontier.

---

## Download & Install (Windows 10 / 11 — 64-bit)

No Unity or extra runtimes required—the installer bundles **both the Game Launcher and 65,340,285 Boars** in a single download!

### Quick Install Steps
1. **Download the Installer:**
   - Go to the **[Latest Release Page](https://github.com/scarydrew/65340285-Boars/releases/latest)** and download **`65340285_Boars_Setup_v0.3.0.exe`** (~109 MB).
   - *(Direct link: [65340285_Boars_Setup_v0.3.0.exe](https://github.com/scarydrew/65340285-Boars/releases/download/v0.3.0/65340285_Boars_Setup_v0.3.0.exe))*
2. **Run the Setup Wizard:**
   - Double-click **`65340285_Boars_Setup_v0.3.0.exe`**.
   - **Windows SmartScreen Notice:** Because this is an indie hobby project without a paid code-signing certificate, Windows Defender SmartScreen may display *"Windows protected your PC"*. Click **More info** → **Run anyway** to launch the installer.
3. **Follow the Wizard:**
   - Installs cleanly into your user folder (`%LocalAppData%\Programs\65340285 Boars`)—no Administrator privileges required.
   - Creates a **Start Menu** shortcut and an optional **Desktop** shortcut for the **65,340,285 Boars Launcher**.
4. **Play!**
   - Launch **65,340,285 Boars** from your Desktop or Start Menu to open the **Scarydrew Studio Game Launcher**, then click **Play**.
   - To uninstall anytime, use **Windows Settings → Installed Apps** (or the Start Menu uninstaller). Your save files are stored safely in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\65,340,285 Boars`.

### Built-In Auto-Updates (In the Launcher!)
The **Scarydrew Studio Game Launcher** automatically checks GitHub Releases on startup (or anytime you click **Check Updates**). When a new version drops:
- A green **New Update Available** banner appears inside the Launcher with a **Download & Install** button and live progress bar.
- Clicking it downloads the latest Setup installer directly from GitHub, closes the old Launcher, upgrades your game & Launcher in-place, and keeps all 3 of your save slots safely intact!

---

## Current Version

- **Latest Release:** [`v0.3.0`](https://github.com/scarydrew/65340285-Boars/releases/tag/v0.3.0) — see [CHANGELOG.md](CHANGELOG.md) for the full list of features, overhauls, and fixes.

---

## Core Gameplay Loop

1. **Gather & Hunt:** Punch boars, fell trees, and shatter granite rocks across a seamless chunk-streamed forest.
2. **Haul & Process:** Manually pick up boar carcasses (`[E]`), load them into the Camp Meat Processor, and store Meat, Wood, and Stone in the Camp Storage Chest (later upgraded with **Warp-to-Bag Backpacks** and **Bulk Deposit All**).
3. **Expand Starter Camp (`[E]` at Tent):** Build and upgrade the **Camp Work Table**, **Weapon Smithy**, **Armor Forge**, **Jeweler's Bench**, **Wayfarer's Hearthstone**, **Golden Boar Totem**, and carrying breakthroughs.
4. **Power Up Anywhere (`[U]` / `[I]` / `[M]`):**
   - **`[U]` / `[K]`:** Character Upgrades & 4-Class Tier-Gated Ability Trees.
   - **`[I]` / `[B]`:** Classic RPG Paperdoll Inventory with live 3D hero preview and 10 equipment slots.
   - **`[M]`:** Interactive World Map tracking cleared frontier regions.
   - **`[H]`:** Hearthstone recall back to Starter Camp.

---

## Controls

| Input | Action |
|---|---|
| `W A S D` / `Shift` / `Space` | Move / Sprint / Jump (leap over dense boar herds) |
| `Left Click` or `F` | Punch / Swing active weapon or tool |
| `E` | Interact / Pick up / Deposit |
| `Q` or `Right Click` | Toss carried item |
| `1` `2` `3` `4` | Hotbar: Fists / Wood Axe / Mining Pick / Weapon |
| `U` or `K` | Character Upgrades & Class Ability Trees |
| `I` or `B` | Inventory, Stats & 3D Paperdoll Equipment |
| `M` | World Map |
| `H` | Wayfarer's Hearthstone (Camp Recall) |
| `Esc` | Close active menu / Toggle Pause Menu |
| `F1` or `` ` `` | Developer Tools Console |

---

## Building the Installer (Developers)

1. Build the Windows standalone player in Unity to `Builds/65340285Boars/65340285Boars.exe`.
2. Ensure [Inno Setup 6](https://jrsoftware.org/isinfo.php) is installed (`winget install --id JRSoftware.InnoSetup --scope user`).
3. Run:
   ```powershell
   .\Installer\build_installer.ps1 -Version "0.3.0"
   ```
   Outputs `Builds/Installer/65340285_Boars_Setup_v0.3.0.exe` ready to attach to a GitHub Release.

---

## Tech Stack

- **Engine:** Unity `6000.7.1f1` (Universal Render Pipeline)
- **UI:** Unity UI Toolkit (`PanelRenderer`, UXML/USS)
- **Camera & Input:** Cinemachine 3.x + Unity Input System
- **Persistence:** 3 independent save slots with sparse bitset registries
- **Launcher & Packaging:** Native WPF Desktop Launcher (`Launcher/`) + Inno Setup 6 single-file Windows installer (`Installer/`)

---

## Tracking Upcoming Ideas, Tweaks & Bugs

Upcoming ideas, balance adjustments, visual tweaks, and bugs are tracked in **[GitHub Issues](https://github.com/scarydrew/65340285-Boars/issues)**. Use the built-in Issue templates (*Idea / Tweak* or *Bug Report*) to log items anytime!
