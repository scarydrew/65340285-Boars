# 65,340,285 Boars

> *One peasant. Bare fists. An endless sea of 65,340,285 wild boars.*

![Living Frontier Settlement](docs/screenshots/07_frontier_inn_settlement.png)

An incremental 3D action-RPG and camp-builder inspired by classic fantasy MMOs and clearing-style incremental games, built in **Unity 6 (6000.7.1f1 URP)** by **Scarydrew Studio**.

Start unarmored in a living medieval frontier settlement anchored by a cozy **Frontier Inn** and a roaring campfire. Punch boars, chop trees, smash rocks, haul carcasses through your open-air meat grinder, unlock massive carrying & clearing breakthroughs, spec into **4 classic RPG class trees** (**Warrior**, **Thief**, **Mage**, **Priest**) with castable **`[R]` Ultimates**, forge **80+ visible 3D weapons, tools, armor pieces, torches, and always-on hip lanterns**, slay **5 tiered World Bosses**, shatter the **3-bar Dread Sovereign** and its 363-boar splitting horde, defeat **The Lifeless One**, and clear all **65,340,285 Boars** across the seamless **2.84 km × 2.84 km Grand Frontier** — with **zero prestige** and **100% human-recorded voice acting**!

---

## Screenshots

| Title Screen | 14-Slot 3D Paperdoll Inventory (`[I]`) |
|---|---|
| ![Title Screen](docs/screenshots/01_title_screen.png) | ![14-Slot 3D Paperdoll](docs/screenshots/v060_paperdoll_13slots.png) |

| Weapon Smithy — Clubs, Swords & Daggers | Armor Forge — 30 Decoupled 6-Slot Pieces |
|---|---|
| ![Weapon Smithy](docs/screenshots/v060_weapon_smithy.png) | ![Armor Forge](docs/screenshots/v060_armor_forge.png) |

| Stylized Warrior & Mixed Forest | Twilight Campfire Spit-Roasted Boar |
|---|---|
| ![Stylized Warrior Hero](docs/screenshots/09_stylized_hero_meadow.png) | ![Twilight Campfire Spit Roast](docs/screenshots/10_twilight_spit_roast.png) |

---

## What's New in [`v0.7.5`](https://github.com/scarydrew/65340285-Boars/releases/tag/v0.7.5)

- **100% Human-Recorded Voice Acting & Synced Subtitles:** All 14 cinematic and Derrick Hartman boss-briefing voice lines are newly recorded, broadcast-mastered (`-16 LUFS` / `-1.5 dBTP`), and word-for-word synced with in-game subtitles.
- **UV-Accurate Boar Tiers 1–5 & Subtle Aura Wisps:** Dedicated per-tier hide albedo + targeted emission masks across all 5 evolution tiers — russet tribal stripes (**T2**), frosted steel-sheen mane & icy-cyan eyes (**T3**), volcanic obsidian hide with glowing molten lava fissures (**T4**), and royal crimson-obsidian hide with gilded filigree veins & golden eyes (**T5**) — paired with subtle organic bone bulk-up and distance-culled ember/gold spark wisps.
- **Distinct Class Ability & `[R]` Ultimate Spell VFX + Low-VFX Mode:**
  - **Warrior** Sweeping Cleave / Titan Sweep crescent slash arcs & spinning **Whirlwind** cyclone blades.
  - **Thief** twin crimson-violet **Double-Strike** X-slash glints & radial **Fan of Knives** throwing-dagger bursts.
  - **Mage** icy-cyan **Frost Nova** shock rings, blazing **Pyroblast Overdrive** fire bursts, & orbiting **Inferno Nova** flame ring.
  - **Priest** radiant golden **Consecration** sacred ground sigil & rising healing light motes.
  - One-click **Low-VFX Mode** toggle in `Settings → Graphics` for ultra-clean visibility and locked FPS during endgame clears.
- **18 Steam-Ready Achievements + Custom 3D App Icon:** Account-wide milestone tracker (`boars_achievements.json`, pre-wired for `Steamworks.NET`) with gold HUD unlock toasts, a full **Achievements** browser in the Title & Pause menus, and a custom in-engine 3D Warboar Windows `.exe` icon.
- **Steam Retail Polish & Onboarding:** 4 minimal one-time first-grab camp tips (boar → Meat Grinder, meat/wood/stone → Storage Chest), comfortable **30% default Master Volume** with boosted boar grunts/squeals, a full **Credits** screen, **`Scarydrew Studio`** save directory with automatic legacy migration, and retail gating for `[F1]` Dev Tools (`-devtools` flag) and Tuning Studio live-link.
- **Includes All `v0.7.1–v0.7.4` Upgrades:** Frontier Torch & 4 always-on URP Hip Lanterns, 4 renamed classes + unified 5-rank `[R]` Ultimates, Boss Blessing reward modals, map-wide `[G]` Boar-Sense (down to `3s` CD at max rank), 3-full-bar Dread Sovereign splitting finale (`363` boars → `65,340,285` → Lifeless One battle), and Derrick Hartman's `!` Straggler Failsafe.

*See [CHANGELOG.md](CHANGELOG.md) for the complete version history and detailed release notes.*

---

## Download & Install (Windows 10 / 11 — 64-bit)

No Unity or extra runtimes required—check the **[Latest Release Page](https://github.com/scarydrew/65340285-Boars/releases/latest)** for the newest Windows build and release notes.

### Save Files
- Your 3 independent save slots and account-wide achievements are stored safely in:
  `%USERPROFILE%\AppData\LocalLow\Scarydrew Studio\65,340,285 Boars`
- Existing saves from older pre-`v0.7.5` (`DefaultCompany`) builds are **migrated automatically** on first launch!

---

## Core Gameplay Loop

1. **Gather & Hunt:** Punch boars, fell trees, and shatter boulders across the seamless `2.84 km` Grand Frontier as the boar herd evolves across 5 tiers toward `65,340,285`.
2. **Haul & Process:** Pick up boar carcasses (`[E]`) or vacuum them with the **Magnetic Satchel Charm**, grind them in the Camp Meat Processor, and store Meat, Wood, and Stone in the Camp Storage Chest (upgradable with **Warp-to-Bag Backpacks** and **Bulk Deposit All**).
3. **Expand Starter Camp (`[E]` at Tent):** Upgrade the **Camp Work Table** (including the **Lights** tab for Torches & 4 always-on Hip Lanterns), **Weapon Smithy**, **Armor Forge**, **Jeweler's Bench**, **Wayfarer's Hearthstone**, **Hunter's Boar-Sense Horn**, **Golden Boar Shrine**, and carrying breakthroughs.
4. **Slay Bosses & Clear the Realm (`[U]` / `[I]` / `[M]` / `[R]` / `[H]` / `[G]`):**
   - **`[U]` / `[K]`:** Character Upgrades & 4-Class Tier-Gated Ability Trees (**Warrior**, **Thief**, **Mage**, **Priest**).
   - **`[R]`:** Cast your Class Ultimate (**Whirlwind**, **Fan of Knives**, **Inferno Nova**, **Consecration**) — sprint hands-free through entire herds!
   - **`[I]` / `[B]`:** Classic RPG Paperdoll Inventory with live 3D hero preview and **14 equipment slots** (including Hip Lantern!).
   - **`[M]`:** Interactive World Map tracking cleared frontier regions & revealed World Bosses.
   - **`[H]`:** Wayfarer's Hearthstone (`2.5s` channel recall back to Starter Camp).
   - **`[G]`:** Hunter's Boar-Sense Horn (map-wide Golden Spirit Wisp + 45s compass beacon to the nearest remaining boar).

---

## Controls

| Input | Action |
|---|---|
| `W A S D` / `Shift` / `Space` | Move / Sprint / Jump (leap over dense boar herds) |
| `Left Click` or `F` | Punch / Swing active weapon or tool |
| `E` | Interact / Pick up / Wide Scoop / Deposit |
| `Q` or `Right Click` | Toss carried item |
| `1` `2` `3` `4` | Hotbar: Fists / Wood Axe / Mining Pick / Weapon |
| `R` | Cast Class Ultimate |
| `U` or `K` | Character Upgrades & Class Ability Trees |
| `I` or `B` | Inventory, Stats & 3D Paperdoll Equipment |
| `M` | World Map |
| `H` | Wayfarer's Hearthstone (`2.5s` Camp Recall) |
| `G` | Hunter's Boar-Sense Horn (Map-Wide Nearest Boar Tracker) |
| `Esc` | Close active menu / Toggle Pause Menu |

*(Developers: launch with `-devtools` to enable the `[F1]` / `` ` `` Developer Tools console on standalone builds.)*

---

## Tech Stack

- **Engine:** Unity `6000.7.1f1` (Universal Render Pipeline)
- **UI:** Unity UI Toolkit (`PanelRenderer`, UXML/USS)
- **Camera & Input:** Cinemachine 3.x + Unity Input System
- **Persistence:** 3 independent save slots with sparse bitset registries, Schema v2, atomic `.bak` backups, and Steam-ready `AchievementManager` + `SteamBridge`
- **Packaging:** Native WPF Desktop Launcher (`Launcher/`) + Inno Setup 6 Windows installer (`Installer/`)

---

## Tracking Upcoming Ideas, Tweaks & Bugs

Upcoming ideas, balance adjustments, visual tweaks, and bugs are tracked in **[GitHub Issues](https://github.com/scarydrew/65340285-Boars/issues)**. Use the built-in Issue templates (*Idea / Tweak* or *Bug Report*) to log items anytime!
