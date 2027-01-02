# Changelog

All notable changes to **65,340,285 Boars** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [0.7.5] - 2027-01-02

> **The Steam-Ready Voiceover, Boar Tier Visuals, Class Spell VFX & Achievements Update** — Replaces all 14 voice lines with studio-mastered human voice acting, upgrades Boar Tiers 1–5 with UV-accurate hide textures & targeted glowing emission masks, adds distinct asset-pack spell & Ultimate VFX with a Low-VFX toggle, introduces 18 Steam-ready Achievements, a custom 3D Windows app icon, 4 minimal first-grab camp tips, 30% default Master Volume with boosted boar vocalizations, Credits screen, and full Steam retail hygiene!

### Added
- **100% Human-Recorded & Mastered Voice Acting (`Assets/Audio/VO/`, `CinematicDirector.cs`, `TownNpcController.cs`):** Replaced all 14 intro, ascension, outro, and Derrick Hartman boss-briefing clips with broadcast-mastered (`-16 LUFS` / `-1.5 dBTP`) human recordings and synced all in-game subtitles word-for-word.
- **UV-Accurate Boar Tiers 1–5 & Distance-Culled Aura Wisps (`Assets/Resources/BoarTiers/`, `BoarEntity.cs`):** Generated dedicated per-tier Albedo + targeted Emission masks (`T2` russet tribal stripes, `T3` steel-frosted dorsal mane & glowing cyan eyes, `T4` volcanic obsidian with glowing molten lava fissures, `T5` royal crimson-obsidian with gilded filigree veins & golden eyes), organic muscular bone bulk-up, and a shared zero-GC ember/gold spark emitter for nearby T4/T5 boars.
- **Class Ability & `[R]` Ultimate Spell VFX + Low-VFX Mode (`SpellVfxManager.cs`, `PlayerCombatGatherer.cs`, `PlayerUltimateController.cs`, `GameSettings.cs`, `TitleMenu.uxml`):**
  - Added Warrior Cleave / Titan Sweep crescent slash arcs, Thief twin crimson-violet Double-Strike X-slash glints, Mage icy-cyan Frost Nova rings & blazing Pyroblast Overdrive fire bursts, plus distinct visual signatures for all 4 `[R]` Ultimates (Whirlwind spinning blades, Fan of Knives radial dagger bursts, Inferno Nova 3-flame orbiting ring, Priest Consecration sacred golden ground sigil).
  - Added **Low-VFX Mode** toggle in `Settings → Graphics` reducing particle density ~75% and hiding aura wisps & slash trails on demand.
- **18 Steam-Ready Achievements (`AchievementCatalog.cs`, `AchievementManager.cs`, `SteamBridge.cs`, `HUDController.cs`, `TitleMenuController.cs`):** Account-wide milestone tracker (`boars_achievements.json`) with gold HUD unlock toasts, chime SFX, retroactive sync on save load, full **Achievements** browser in Title & Pause menus, and `Steamworks.NET` adapter ready for instant Steam integration.
- **Custom 3D Windows App Icon (`AppIconGenerator.cs`, `Assets/Art/Icons/AppIcon_512.png`):** In-engine 3D portrait of the Tier 5 Colossal Warboar framed in a dark ember-gold badge, assigned to Windows Standalone `PlayerSettings`.
- **4 Minimal First-Grab Onboarding Hints & Credits Screen (`GameState.cs`, `PlayerCarryInventory.cs`, `HUDController.cs`, `TitleMenu.uxml`):** One-time non-blocking camp tips for first grabbed boar, meat, wood, and stone (auto-dismissing on deposit), plus a full **Credits** screen on the Title Menu.

### Changed & Fixed
- **Steam Retail Hygiene (`DevToolsController.cs`, `TuningLiveBridge.cs`, `ProjectSettings.asset`, `GameState.cs`):** Gated `[F1]` Dev Tools behind Editor/Dev builds or `-devtools` CLI arg, gated `TuningLiveBridge` localhost polling behind Editor/Dev or `-tuning-studio`, updated Company Name to **`Scarydrew Studio`** with automatic non-destructive save migration from `DefaultCompany`.
- **Audio Mix Polish (`GameSettings.cs`, `ProceduralAudio.cs`, `TitleMenu.uxml`):** Set default Master Volume to a comfortable **30%** (including frame-0 startup gains) and boosted boar grunt, hit, aggro snort, and deep squeal vocalizations so herds sound lively in combat.

---

## [0.7.0] - 2026-12-31

> **The Combat, World Bosses, Multi-Phase Final Siege & Studio Audio Overhaul** — Adds active Player Health, Campfire Health + Stamina healing, the **Iron Vitality** upgrade, **Armor Defense & Max HP** across all 30 Armor & 5 Amulet items, passive-until-attacked retaliatory boar combat, player collapse + dropped loot pack recovery with Compass & Map markers, **5 pre-tiered Heroic Fantasy Creature World Bosses** granting stackable permanent Blessings, a full **3-Phase Final Boss Boar (*THE DREAD SOVEREIGN*)** with ground-telegraphed Charges, Fire Projectiles, AoE Eruptions, zero-clip camp navigation, and a **363-boar (`K = 3`) Matryoshka Splitting Horde Finale** capped by a **Grand Victory Screen**, plus a studio-grade **Universal Sound FX & Ultimate Game Music** audio overhaul — all calibrated across **5,000 full playthrough simulations** and **10,000 real camp-collider clipping trials**!

### Added
- **Player Health, Iron Vitality Upgrade, Gear Defense & Campfire Healing (`PlayerVitals.cs`, `StatCalculator.cs`, `UpgradeCatalog.cs`, `GearCatalog.cs`, `HUD.uxml`, `HUD.uss`, `HUDController.cs`, `InventoryMenuController.cs`):**
  - Added active **Health** with a crisp crimson HUD bar stacked above Stamina, damage vignette pulse, gentle out-of-combat regeneration, and rapid **Campfire Sanctuary Health + Stamina restoration** (scaling with Roasting Spit).
  - Added **`Iron Vitality`** (24 ranks) to `[U]` Player Upgrades for Max Health, base Defense, and faster recovery.
  - Populated tier-scaled **Defense & Max HP** across all 30 Armor Forge items (Head, Shoulders, Chest, Hands, Legs, Feet) and all 5 Amulets, feeding into a smooth RPG diminishing-returns mitigation formula (`Def / (Def + K_tier)`, capped at `78%` DR) displayed live in `[I]` Inventory.
- **Reactive Boar Retaliation AI & Death Loot Pack Recovery (`BoarEntity.cs`, `DeathLootPile.cs`, `GameState.cs`, `WorldMap.uxml`, `WorldMapController.cs`):**
  - Boars remain **100% passive until attacked**; surviving hits triggers a snappy **chase → mini-charge lunge → hop-back** retaliation loop. Once you 1-shot boars they die harmlessly, while entering a new Evolution Tier with Cleave creates spicy multi-boar pulls!
  - Falling to `0` HP triggers a dramatic collapse, drops **every carried item** into a glowing **`DeathLootPile`** with a vertical skyward beacon (persisted in saves!), respawns you safely at Starter Camp with full HP/Stamina, and marks your pack with a crimson **`☠`** indicator on both the **top Compass** and **`[M]` World Map** until recovered.
- **5 Pre-Tiered Heroic Fantasy Creature World Bosses (`WorldBossCatalog.cs`, `WorldBossEntity.cs`, `WorldSpawner.cs`):**
  - Placed 5 fixed-tier URP animated bosses radially from `119m` (easily reached before Tier 2, well clear of Camp) out to `1,152m` across the 2.84 km Frontier — stumbling onto a higher-tier boss displays a crimson **`⚠ DANGER`** warning and sends under-geared players packing:
    - **Tier 1 (`119m NE`) — *BLOODFANG ALPHA* (Werewolf):** Permanent `+20% Base Damage & +15% Move Speed` (*Mark of the Alpha*)
    - **Tier 2 (`287m NW`) — *IRONJAW WARLORD* (Orc):** Permanent `+25% Max Health & +25% Armor Defense` (*Warlord's Bastion*)
    - **Tier 3 (`530m SE`) — *CRAGHEART CYCLOPS* (Cyclops):** Permanent `+3 Cleave Targets & +1.25m Cleave Reach` (*Cyclopean Sweep*)
    - **Tier 4 (`827m SW`) — *VENOMMAW HYDRA* (Hydra):** Permanent `+15% Crit Chance & +0.75x Crit Multiplier` (*Hydra's Venom*)
    - **Tier 5 (`1,152m N`) — *MALAKOR THE DREAD LORD* (Demon Lord):** Permanent `+35% All Yield, +35% Boar XP & +25% Base Damage` (*Dread Lord's Dominion*)
  - All 5 bosses appear on the **`[M]` World Map** (`⚔` while alive, `✓` when slain) and count toward `World Boss Blessings` in `[I]` Inventory.
- **3-Phase Final Boss Boar (*THE DREAD SOVEREIGN*) & Matryoshka Splitting Horde Finale (`FinalBossBoar.cs`, `WorldSpawner.cs`, `HUDController.cs`):**
  - Spawns attacking Starter Camp the moment the 1,000,000th regular boar falls (`65,000,000` credit → final `340,285` = exact `65,340,285 / 65,340,285`), complete with Camp Under Siege alarm modal, crimson compass alert, and a **25% / 50% / 75% phase-notched Boss Health Bar**.
  - **Phase 1 (`100% → 75%`):** `4.8×` building-sized scale, **NO fire in its eyes**, melee + **Red-Rectangle Ground-Telegraphed Charge Attack** (`1.18s` fair dodge window).
  - **Phase 2 (`75% → 50%`):** **Blazing fire ignites in both eyes!** Continues Charge + fires dodgable asset-pack **Fire Spell Projectiles** (`NS_FX_Projectile_Fire`).
  - **Phase 3 (`50% → 0%`, faster tempo below `25%`):** **Smoothly grows to colossal `6.2×` scale**, intensifies ember aura, continues Charge + 3-orb Fire Projectiles + casts **telegraphed Red-Circle AoE Ground Spell Eruptions** (`PS_FireParticle`).
  - **Zero-Clip Camp Arena Navigation:** Dynamically queries all 59 live camp colliders — verified at **`0 / 10,000` (`0.0000%`) building/prop clips** and **`0 / 10,000` stuck trials** across `65,769` simulated charge dashes!
  - **Matryoshka Splitting Horde Finale (`K = 3` — live benchmarked at `73.2 FPS` at 243 peak simultaneous boars, smooth on lower-spec PCs, backed by a 260-boar live safety queue!):** On defeat, the Boss shatters into `3` T5 → `9` T4 → `27` T3 → `81` T2 → `243` T1 boars (`363` total cascading boars) for a joyful endgame cleave explosion leading into the celebratory **Grand Victory Screen**!
- **Studio Sound Pack Audio Overhaul (`ProceduralAudio.cs`, `JuiceManager.cs`, `SceneBuilder.cs`):**
  - Integrated 27 cherry-picked studio clips from *Universal Sound FX* & *Ultimate Game Music Collection* (auto-RMS mastered with soft-knee tanh limiting + automatic procedural fallbacks for public clones): multi-variant boar grunts/squeals, monster roars, male hurt/collapse voices, fire spell casts, AoE blasts, heavy charge whooshes, metallic armor deflection pings, gravel/dirt footsteps, treasure coins, orchestral level-up, brass boss siege horn, World Boss blessing fanfare, and grand victory fanfare!
  - Added 3-state dynamic equal-power music crossfader (**Guild Tavern** in peaceful Camp ↔ **4-Track Orchestral Frontier** ↔ **Epic Boss Battle Theme** during Camp Siege / Split Horde).
- **Dev Tools Combat & Boss Suite (`DevTools.uxml`, `DevToolsController.cs`):**
  - Added **`God Mode`**, **`-35% Player HP`**, **`Test Collapse`**, **`T1–T5`** tier preview, **`Spawn Final Boss`**, **`Next Boss Phase`**, **`Trigger Split`**, **`Split K: 5/4/3`** toggle, and 1-click teleports to all **5 World Bosses (`T1 Wolf`–`T5 Dem`)**.

### Changed & Fixed
- **Dramatic Boar Size Scaling & Tier-by-Tier Reshading (`BoarEvolution.cs`, `BoarEntity.cs`, `HitTargetBase.cs`):**
  - Shrunk starter Tier 1 boars to `0.68×` and scaled up dramatically across all 5 tiers (`T1: 0.68× Wild Boar` → `T2: 0.94× Russet Bristleback` → `T3: 1.24× Gunmetal-Steel Ironhide` → `T4: 1.58× Blood-Crimson Ancient Tusker` → `T5: 2.00× Mythic Amethyst Colossal Warboar`) using fur-masked URP materials that preserve every bristle, tusk, and shadow.
- **5,000-Run Monte Carlo Combat Calibration (`BoarEvolution.cs`, `WorldBossCatalog.cs`, `StatCalculator.cs`):**
  - Calibrated tier boar attack damage, armor DR curve, World Boss HPs (~`20–28s` intended-tier duels, `0.00%` win rate when 2 tiers undergeared), and Final Boss HP (`650B`, median `35.8s` 3-phase battle, `<= 1.2%` class parity).

---

## [0.6.1] - 2026-12-31

> **Bulletproof Standalone Text Rendering, Display/Resolution Picker & UI Readability Overhaul** — Fixes invisible/missing UI text on external Windows machines by bundling open-license **Inter** TextCore SDF font assets (`Persistent` atlases) directly into `Assets/Resources/Fonts/`, switches Windows Standalone Graphics API priority to **Direct3D 11 first (D3D12 fallback)** for universal GPU compatibility, adds a **Resolution Picker**, **UI Scale slider (75%–150%)**, **HUD Text Backdrop slider**, **Floating Text Scale slider**, and **Auto-Boost Small Screens** toggle to Settings, raises the typography readability floor across every screen, and upgrades Windowed mode in both the game and Launcher!

### Fixed
- **Missing UI Text on Standalone PCs (`Assets/Resources/Fonts/`, `PanelTextSettings.asset`, `Tokens.uss`, `link.xml`):**
  - Bundled open-license **Inter** (`Regular`, `SemiBold`, `Italic`, `SemiBoldItalic`, SIL OFL 1.1) with `includeFontData = true` and generated persistent TextCore SDF `FontAsset` atlases (`dynamicDataPersistence = Persistent`) plus a `LegacyRuntime-Fallback SDF` fallback asset.
  - Explicitly wired `Inter-Regular SDF.asset` to `PanelTextSettings.asset`, `:root` (`-unity-font-definition`) in `Tokens.uss`, and `SceneBuilder.cs`, with `Assets/link.xml` preserving `UIElementsModule` and `TextCore` assemblies against build stripping.
  - Set Windows Standalone Graphics API priority to **Direct3D 11 first, Direct3D 12 second** for reliable SDF text rendering across integrated/older GPUs and laptops.
  - Updated `WorldStationIndicator.cs` 3D signposts to use bundled `Inter-SemiBold` with crisp dark outlines.
- **Windowed Mode & Launcher Sizing (`ProjectSettings.asset`, `GameSettings.cs`, `Launcher/GameLauncher.cs`):**
  - Enabled `resizableWindow: 1` and raised default windowed fallback from `1024×768` to `1280×720`.
  - Replaced hardcoded `1920×1080` Windowed launch args in `GameLauncher.cs` with desktop-aware `SystemParameters.WorkArea` sizing so windowed mode fits comfortably on 720p/768p laptops and high-DPI displays.
- **Modal Flex Overlap & Scrollbars (`TitleMenu.uss`, `InventoryMenu.uss`):**
  - Added `flex-shrink: 0` on title card buttons/footer and modal headers/footers so nothing overlaps at any UI Scale, and styled Settings & Inventory scrollbars to match the beveled dark-gold theme.

### Added & Improved
- **Full 5-Tab Modern PC Settings Suite (`GameSettings.cs`, `TitleMenu.uxml`, `TitleMenu.uss`, `TitleMenuController.cs`, `HUDController.cs`):**
  - Reorganized Settings into 5 clean category tabs (**DISPLAY**, **GRAPHICS**, **INTERFACE**, **AUDIO**, **CONTROLS**):
    - **DISPLAY:** **Window Mode**, **Resolution** (auto-detecting monitor **Native** resolution + cycling all supported `Screen.resolutions` and smart windowed auto-fit), **VSync**, **Frame Rate Cap** (`Uncapped / 30 / 60 / 120 / 144 / 240 FPS`), **Brightness / Exposure (`60%–140%`)**, **Show FPS Counter** (live HUD FPS + ms pill), plus a quick **UI Scale** slider right on page 1.
    - **GRAPHICS:** **Quality Preset** (`Low / Medium / High / Ultra / Custom`), **Render Scale (`60%–125%`)**, **Texture Quality** (`Full / Half / Quarter`), **Anti-Aliasing MSAA**, **Draw Distance**, **Shadow Distance**, **Anisotropic Filtering** (`Off / Per-Texture / Forced On`), **Bloom Glow**, **Vignette**.
    - **INTERFACE:** **UI Scale (`75%–150%`)**, **Auto-Boost Small Screens**, **HUD Text Backdrop (`0%–100%`)**, **Floating Text Scale (`75%–160%`)**, **Floating Damage Numbers**, **Show Top Compass**.
    - **AUDIO:** Master, Music, Ambient, SFX, UI / Menu Sounds, Mute When Unfocused.
    - **CONTROLS:** Mouse Sensitivity, **Invert Camera Y**, **Invert Camera X**, FOV, Camera Distance, Screen Shake, Hit-Stop, plus an in-menu **Keybindings Reference** card.
- **True In-Launcher Updating — Zero Setup Wizard (`Launcher/GameLauncher.cs`, `Launcher/build_launcher.ps1`, `Installer/build_installer.ps1`):**
  - Upgraded the Game Launcher to prefer **`65340285_Boars_Update_vX.Y.Z.zip`** from GitHub Releases and apply updates directly inside the Launcher with a live **Download → Extract → Atomic Swap** progress bar (zero setup wizard, preserving saves, play history & custom launch args), plus automatic SHA-256 Launcher self-updating when `GameLauncher.exe` changes (and silent `/VERYSILENT` fallback for legacy `.exe`-only releases).
  - Updated `Installer/build_installer.ps1` to generate both the first-time Windows Setup `.exe` and the in-launcher Update `.zip` package.
- **Typography Floor, WCAG Contrast & Responsive Modals (`Tokens.uss`, `HUD.uss`, `TitleMenu.uss`, `InventoryMenu.uss`, `CharacterMenu.uss`, `TentMenu.uss`, `WorldMap.uss`, `DevTools.uss`, `WorkTableMenuController.cs`):**
  - Eliminated `9px–11px` micro-text across all menus and HUD elements, brightened secondary/muted text tokens for WCAG 4.5:1+ contrast, added configurable frosted dark pill backings to HUD edge clusters, and made all modal windows responsive (`max-width: 94%; max-height: 92%`).

---

## [0.6.0] - 2026-12-29

> **The 5,000-Run Monte Carlo Economy Overhaul & 75-Item / 13-Slot RPG Expansion** — Rebalances the entire game across 8,200+ simulated Monte Carlo playthroughs (10 player archetypes, 4 classes, 3 weapon styles) into a tight, dopamine-packed **4–6 hour** incremental arc (`100%` completion across all builds, `≤ 8%` class parity, `2.8%` weapon-style parity), expands gear from 27 → **75 unique tiered items across 13 decoupled Paperdoll slots**, adds 6 brand-new incremental Player & Settlement upgrades, scales Boar/Tree/Rock HP sharply at every Herd Evolution tier-up, and mathematically audits & aligns all 14 3D hand-held weapons and tools!

| 13-Slot RPG 3D Paperdoll (`[I]`) | Weapon Smithy — 15 Clubs/Maces, Swords & Daggers |
|---|---|
| ![13-Slot 3D Paperdoll](docs/screenshots/v060_paperdoll_13slots.png) | ![Weapon Smithy](docs/screenshots/v060_weapon_smithy.png) |

| Armor Forge — 30 Decoupled 6-Slot Armor Pieces |
|---|
| ![Armor Forge](docs/screenshots/v060_armor_forge.png) |

### Added
- **75 Unique Tiered RPG Items Across 13 Decoupled Paperdoll Slots (`GearCatalog.cs`, `GameState.cs`, `InventoryMenuController.cs`, `HeroEquipmentVisuals.cs`):**
  - **Decoupled 6-Slot Armor Sets (`Armor Forge`, 30 items, T1–T5 each):** **Head (5)**, **Shoulders (5 — new slot!)**, **Chest (5)**, **Hands / Gloves (5 — decoupled from Chest!)**, **Legs (5)**, and **Feet / Boots (5 — decoupled from Legs!)**. Every armor slot toggles its own real 3D skinned meshes independently on your hero with 5 distinct visual tier finishes (Common Leather → Outrider Bronze → Stormguard Steel → Grand Marshal Gold → Legendary Boarslayer).
  - **15 Weapons Across 3 Distinct Combat Styles (`Weapon Smithy`, T1–T5 each):** **5 Clubs & Maces** (crushing base damage & huge crit multiplier), **5 Swords** (wide cleave arcs & balanced power), and **5 Daggers** (blinding swing speed, high crit chance & crisp fast blade-flick audio).
  - **15 Gathering Tools & Chained Backpacks (`Work Table`, T1–T5 each):** **5 Chained Backpacks** (*Woven → Leather → Stormguard → Runeforged → Titan's Dimensional Pack* at `950M`), **5 Wood Axes**, and **5 Mining Pickaxes**.
  - **15 Rings & Amulets (`Jeweler's Bench`, T1–T5):** **10 Rings** (2 distinct options per tier: Combat vs. Harvest) and **5 Amulets** culminating in the `14B` *Amulet of the Eternal Grind*.
  - Added **13-slot Paperdoll UI** (`[I]`) framing the rotatable 3D hero and **dynamic category filter tabs** in all 4 crafting stations (`All`, `Clubs & Maces`, `Swords`, `Daggers`, `Head/Shoulders/Chest/Hands/Legs/Feet`, `Rings/Amulets`, `Backpacks/Axes/Pickaxes`).
- **6 New Incremental Breakthrough Upgrades (`UpgradeCatalog.cs`, `StatCalculator.cs`, `PlayerCombatGatherer.cs`, `WorldSpawner.cs`):**
  - **Player Upgrades (`[U]`):** **Earthshaker Shockwave** (massive late-game AoE ground tremor + sweeping screen-clear reach), **Boar-Slayer's Frenzy** (kill-streak Damage, Swing Speed & Sprint momentum), and **Overkill Cascade** (excess killing-blow damage splashes onto neighboring targets in a domino chain).
  - **Settlement Upgrades (`Frontier Inn`):** **Frontier Sawmill** (compounding Wood yield + Golden Oaks worth `5×` Wood), **Stormguard Quarry Derrick** (compounding Stone yield + Golden Ore Boulders worth `5×` Stone), and **Frontier War Banner** (compounding global Damage & Boar XP).
- **Herd-Evolution Tier-Gated Workstations (`TentMenuController.cs`, `GameState.cs`):**
  - Work Table, Weapon Smithy, Armor Forge, and Jeweler's Bench Ranks `Lv 1–5` unlock in lockstep with Herd Evolution Tiers `1–5`, ensuring every tier-up simultaneously ramps world toughness AND unlocks 15 fresh pieces of Tier gear!

### Changed & Fixed
- **5-Tier Combat Sawtooth & Tier-Scaled Boar/Tree/Rock HP (`BoarEvolution.cs`, `ResourceNode.cs`, `WorldSpawner.cs`, #39):**
  - Rebalanced the 5 Herd Evolution breakpoints across the exact `1,000,000` physical boars (`1K → 20.8K → 215.8K → 564.2K → 1,000,000` = `65,000,000` exact credit!) with sharply scaling Boar, Tree, AND Rock HP (`T1: 80/72/72` → `T2: 1,350/960/960` → `T3: 135K/92K/92K` → `T4: 42M/28M/28M` → `T5: 2.6B/1.7B/1.7B`) so players hit a thrilling **6–10 hit** wall on every evolution before powering down to 1-shot + Overkill Cascade!
- **Weighted Boar-Credit Next-Tier HUD Counter (`HUDController.cs`, #36):**
  - Updated the Next-Tier milestone display beneath the main `X / 65,340,285` counter to track weighted boar credit (`+5` per T2 boar toward `100,000`, `+20` per T3 boar toward `4,000,000`, etc.) so both counters advance identically.
- **Decoupled Bag Capacity vs. Wide Scoop (`StatCalculator.cs`, `UpgradeCatalog.cs`, #37):**
  - Removed carry-capacity multiplication from **Wide Scoop & Harvest Net** (`CampWovenPack`) and curbed runaway early carry math (`T2` entry bag now ~`39` instead of `6.7M`).
- **Turbo Meat Grinder Moved to Settlement Upgrades (`UpgradeCatalog.cs`, `GameState.cs`, #38):**
  - Relocated Grinder speed & batch upgrades from `[U]` Player Upgrades into Frontier Inn Settlement Upgrades (`CampFastGrinder`), with automatic seamless save migration for existing v0.5.0 saves!
- **Magnetic Satchel Charm Gated to Tier 3–4 (`UpgradeCatalog.cs`, `StatCalculator.cs`, #41):**
  - Capped at **5 focused ranks** (`8m → 28m`) and gated behind **Work Table Lv 3** (`280K` base cost) so manual Wide Scoop stays exciting all through Tiers 1–3.
- **Meat vs. Wood/Stone Resource Parity & Exponential Costs (`StatCalculator.cs`, `GearCatalog.cs`, #42, #43):**
  - Balanced tier multipliers and new Sawmill/Quarry upgrades so `Meat : (Wood/Stone)` holds steady around `1.38×–2.04×` across Tiers 2–5, with endgame packs in hundreds of millions (`950M`) and T5 Legendaries scaling into billions (`3.4B–14B`).
- **Cozy Backpack / Magnet Warp SFX (`ProceduralAudio.cs`, #40):**
  - Replaced the sharp sword-like cast sound on Backpack & Auto-Magnet pickups with a soft, warm magical satchel-tuck pop & leather rustle.
- **All 14 Hand-Held 3D Weapons & Tools Audited & Aligned (`SceneBuilder.cs`):**
  - Mathematically audited every mounted weapon & tool mesh in Play Mode Idle pose and visually verified all 14 models in a close-up grip sheet—fixing backwards/sideways swords, downward-pointing daggers, flipped axe blades, sideways warhammer heads, and palm-grip positions so every handle sits snugly in the hero's palm pointing cleanly forward.

---

## [0.5.0] - 2026-12-28

> **The Living Frontier Settlement, Hero & Lush Meadow Overhaul** — Transforms Starter Camp into a 32m **Living Frontier Inn & Settlement** with 6 fully crafted workstations (including an overhauled **Master Jeweler's Atelier**, **Open-Air Meat Grinder**, and **Campfire Spit-Roasted Boar with Apple**), upgrades the player to a **4K Stylized Humanoid Warrior** with 3-hit combos and skeleton-agnostic **Humanoid Hand IK** carrying & single-arm punching, adds **132m GPU-instanced opaque wind-swaying grass**, sunlit ferns, wildflowers, mushrooms, soaring birds, and smart Meat Grinder interaction priority!

| Living Frontier Inn & Settlement | Master Jeweler's Atelier |
|---|---|
| ![Living Frontier Settlement](docs/screenshots/07_frontier_inn_settlement.png) | ![Master Jeweler's Atelier](docs/screenshots/08_jeweler_and_grinder.png) |

| Stylized Warrior Hero & Mixed Forest | Twilight Campfire Spit-Roasted Boar |
|---|---|
| ![Stylized Warrior Hero](docs/screenshots/09_stylized_hero_meadow.png) | ![Twilight Campfire Spit Roast](docs/screenshots/10_twilight_spit_roast.png) |

### Added
- **Expanded 32m Living Frontier Settlement (`SettlementBuilder.cs`, `SceneBuilder.cs`):**
  - Replaced the basic starter tent with a two-story half-timbered **Frontier Inn** featuring a raycast-flush mounted boar trophy bust, glowing wall sconces, tavern sign, front porch stairs, and forward-facing mailbox.
  - Expanded the flat settlement plateau to `33m` (`WorldHeightField.cs`), camp speed cap to `31m` (`ThirdPersonController.cs`), and resource exclusion zones while preserving the exact **1,000,000 finite physical boars** across the `2.84 km` Grand Frontier.
  - Dressed the courtyard with strictly outdoor medieval landmarks: Wishing Well, Bounty Board, South Stone Archway, SE Lookout Watchtower (seated cleanly inside the fence arc), Supply Wagon, Horse Watering Trough, Merchant Handcart, Outdoor Inn Patio Table, Bonfire Benches, Training Dummies, freestanding Streetlamps, partial perimeter fence arcs with 4 open N/S/E/W roads, and natural outer-settlement garden flora.
  - Added crisp RPG **Floating World-Space Station Signposts (`WorldStationIndicator.cs`)** over Frontier Inn, Meat Grinder, Storage Chest, Work Table, Weapon Smithy, Armor Forge, and Jeweler's Bench that dynamically shift from muted `Build Site` to bright gold once built, smoothly fade out at `26m–38m`, and hide during menus.
- **Overhauled Master Jeweler's Atelier (`SceneBuilder.cs`):**
  - Rebuilt the Jeweler's Bench into an open-air artisan workshop matching the Armor Forge and Weapon Smithy: royal-blue velvet display mat with gold inlay trim, 5 glowing faceted crystal clusters, stacked gold coins, gilded goblet, gem-polishing elixirs, blueprint & ring-diagram scrolls, chasing hammer, glowing desk lantern, rising arcane gem shimmer particles, freestanding wrought-iron tripod **gold-smelting brazier** with live flames, iron smelting crucible, locked strongbox, overflowing raw crystal crate, artisan stool, overhead lantern post, and forward-facing guild banners.
- **Campfire Spit-Roasted Boar with Apple (`SceneBuilder.cs`, `CampfireSanctuary.cs`):**
  - Upgraded the campfire Roasting Spit upgrade from a placeholder sphere to a real golden-brown **roasted Wild Boar** skewered lengthwise on a dark forged-iron rotisserie rod with forked wooden posts and a hand crank, slowly turning over the roaring campfire with a bright red medieval **apple** wedged inside its tusked mouth.
  - Positioned the campfire point light directly inside the flames (`y = 0.68m`) below the spit (`y = 1.52m`) so warm fiery light illuminates the boar's underside.
- **AAA 132m Opaque Wind-Swaying Grass & Rich World Flora (`StylizedGrassInstanced.shader`, `AmbientFoliageRenderer.cs`):**
  - Built a custom 100% opaque URP GPU-instanced grass shader (`StylizedGrassInstanced.shader`) with zero alpha-cutout overdraw, full Early-Z rejection, Terrain Normal Transfer `(0, 1, 0)`, dual-wave wind sway, and GPU smooth vertex distance fade.
  - Implemented an incremental `16m × 16m` pooled ring cache (`AmbientFoliageRenderer.cs`) with per-cell camera frustum culling and 2-tier opaque grass LOD (`0–58m` dense 14-blade tuft + `38–132m` 5-blade far tuft) delivering silky-smooth high FPS.
  - Interspersed choppable gnarled trees, mossy dead trunks, sunlit ferns, elephant-ear bushes, pampas reeds, wildflowers, clovers, mushrooms, and lotus accents across the wilderness and settlement fringes.
- **Soaring Ambient Bird Flocks (`AmbientBirdFlockManager.cs`):**
  - Added animated flocks of stylized birds periodically gliding and banking overhead across the Alderwood sky.
- **4K Stylized Humanoid Warrior Hero & Skeleton-Agnostic Hand IK (`HeroHandIKRelay.cs`, `PlayerProceduralAnim.cs`, `HeroEquipmentVisuals.cs`):**
  - Upgraded the hero rig to a 4K URP Stylized Humanoid Warrior with 21 native animation clips, 3-hit weapon swing combos (`WeaponSwing1/2/3`), progressive modular armor, 3 head helms, backpack mount, calibrated hand socket, and Character Preview Studio integration (with automatic fallback to the free GanzSe modular hero on public source clones).
  - Replaced legacy Euler bone offsets with world-space **Unity Humanoid Hand IK (`HeroHandIKRelay.cs`, `OnAnimatorIK`)** so both hands physically cradle carried logs, stones, meat, and boar carcasses snugly in the palms (zero floating, zero crossed arms), and bare-handed combat performs a clean alternating **single-arm punch** with natural torso snap.

### Changed & Fixed
- **Open-Air Meat Grinder, Longer Spit Arc & Smart Interaction Priority (`CampMeatProcessor.cs`, `PlayerInteractor.cs`, `SceneBuilder.cs`):**
  - Removed the tent obscuring the Meat Grinder and rebuilt it as an open-air medieval butcher's mill with a spinning wooden crank wheel, cutting board, cleaver, roast meat, stew pot, and brine barrel.
  - Increased and angled (`+22°`) the Meat Grinder's output discharge velocity so spat-out meat lands cleanly **~5.2–7.0m** out in an unobstructed courtyard collection pile well away from where you stand to load boars.
  - Added strict interaction priority in `PlayerInteractor.cs` so pressing `[E]` within range of the Meat Grinder while carrying boars **always** deposits boars into the grinder instead of trying to pick up meat on the ground (and prioritizes the Storage Chest when carrying resources with full hands).
- **Grounded Wide-Side-Down Boulders & Anti-Rock Boar Clipping (`SceneBuilder.cs`, `BoarEntity.cs`):**
  - Audited all 8 rock prefabs mathematically for bottom-vs-top cross-sectional area, flipping `GraniteRock_Crag` (`180°` X) and restoring `GraniteRock_Wildwood04` (`0°` X) so every boulder rests wide-side-down in the earth.
  - Added boar obstacle avoidance around boulders so wild boars no longer clip inside rocks.
- **Sunlit Foliage & URP Furnace Shader Fixes (`SettlementBuilder.cs`):**
  - Replaced dark third-party foliage canopy shaders and non-URP forge/brazier shaders with sunlit URP/Lit materials and prime-ratio multi-scale terrain tiling (`TL_Grass` + `TL_Moss`) to eliminate distant ground striping.
- **Public Repository Hygiene (`.gitignore`):**
  - Excluded commercial/owned third-party asset directories (`Assets/PaidAssets/`, `Assets/HIVEMIND/`) from source control while keeping automatic free-asset fallbacks intact so public clones build cleanly out of the box.

---

## [0.4.0] - 2026-12-28

> **The Grand Frontier Overhaul** — Shrinks the open world into a tight, action-packed **2.84 km × 2.84 km Grand Frontier** with **1,000,000 finite physical boars** that evolve deterministically across 5 tiers to **65,000,000**, introduces the **Magnetic Satchel Charm** auto-collect, **Hunter's Boar-Sense Horn** golden spirit wisp tracker, solid **Stormguard Stone Border Wall**, mixed stylized forests & boulders, pooled high-FPS world drops, rolling save backups, and mandatory-update enforcement in the Desktop Launcher.

| Upgraded Starter Camp & Golden Boar Shrine | Grand Frontier & 3-Way Stylized Forest |
|---|---|
| ![Upgraded Starter Camp](docs/screenshots/02_starter_camp_upgraded.png) | ![Grand Frontier Forest](docs/screenshots/03_grand_frontier_forest.png) |

| `[G]` Golden Spirit Wisp Tracker | Stormguard Stone Border Wall |
|---|---|
| ![Golden Spirit Wisp](docs/screenshots/04_golden_wisp_tracker.png) | ![Stormguard Stone Border Wall](docs/screenshots/05_frontier_stone_wall.png) |

### Added
- **2.84 km × 2.84 km Grand Frontier & Deterministic 5-Tier Herd Evolution (`BoarEvolution.cs`, #3):**
  - Resized the seamless chunk-streamed map from 23.16 km to **2.84 km × 2.84 km** (`71 × 71 = 5,041` chunks) packed with exactly **1,000,000 finite physical boars**.
  - Boars automatically evolve across **5 deterministic tiers** as you clear the land (`1×` Wild Boar → `5×` Bristleback Boar → `20×` Ironhide Tusker → `50×` Elder Direboar → `100×` Ancient Frontier Behemoth), scaling visually and awarding exact cumulative credit to **65,000,000** (paving the way for the 340,285-boar Final Boss Horde!).
  - Added a dedicated click-**OK** **Herd Evolution Milestone Modal** so tier-up announcements are never overwritten by simultaneous level-up banners.
- **`[G]` Hunter's Boar-Sense Horn — Golden Spirit Wisp Tracker (`BoarTrackerController.cs`):**
  - New 9-rank Camp Tent upgrade (`CampBoarTracker`) that launches a glowing native-URP **Golden Spirit Wisp** (`NS_FX_Projectile_Fire`) gliding **15 meters over 3 seconds** across the terrain toward the exact closest remaining wild boar anywhere on the map, accompanied by a brief Compass & Map beacon.
  - Upgradable cooldown scaling from **180s (3:00)** at Rank 1 down by `-20s` per rank to **20s** at Rank 9, with a live countdown HUD chip matching `[H] Recall`.
- **Magnetic Satchel Charm — Auto-Collect Magnet (`CampLootMagnet`, #5):**
  - New 8-rank Camp Breakthrough upgrade (up to **24m** radius) that passively vacuums fallen boar carcasses, wood, and stone into your pack while sprinting.
  - Deliberately skips Meat Processor output so freshly ground meat still piles up on the ground for a satisfying manual `[E]` Wide Scoop!
- **Solid Stormguard Stone Border Wall:**
  - Enclosed the entire `2.84 km` perimeter at `±1,434m` with a continuous, fully textured medieval stone battlement wall and corner/watch towers, leaving a clean `14m` open grass lane outside the farthest boars, trees, and rocks.
- **2.5-Second Hearthstone Cast Bar (`[H]`):**
  - Wayfarer's Hearthstone now channels over a **2.5-second** HUD cast bar (canceling if you move, swing, or open a menu) before teleporting you home.
- **Save System Schema v2 & Atomic Rolling Backups (#29):**
  - Save files now write atomically (`.tmp` → `.bak` → `.json`) with automatic `.bak` fallback recovery on corruption and seamless migration from `v1` saves.
- **Expanded Developer Tools (`F1` / `` ` ``, #10):**
  - Added one-click **Max All Skills** and **Max All Upgrades**, six granular **Reset-to-0** buttons (*Level, Skills, Upgrades, Camp, Gear, Boars*), live ground-drop telemetry, and updated `2.84 km` frontier teleports.
- **Launcher Live Update Check & Play-Gate Enforcement (`Launcher/GameLauncher.exe`):**
  - Automatically checks GitHub Releases on startup with an immediate update alert banner and gates clicking **PLAY** behind a live release check so friends stay seamlessly updated to the latest build.

### Changed
- **3-Way Mixed Stylized Forest & 4-Way Mixed Rocks:**
  - Replaced the single legacy tree model with a randomized **33.3% 3-way stylized forest mix** (*Deep Forest Broadleaf*, *Handpainted Pine*, and *MeadowLands Oak*) and a **25% 4-way rock mix** (*Granite*, *Rock Cluster*, *Crag Cliff*, and *Mossy Boulder*).
- **Starter Camp Visual Overhaul:**
  - Replaced electric-lamp workbenches with authentic lamp-free medieval wooden workbenches (`Camp Work Table` & `Jeweler's Bench`).
  - Upgraded the *Golden Boar Totem* into the **Golden Boar Shrine** featuring a sculpted stone altar topped with a gleaming gilded boar statue.
  - Replaced placeholder crates and low-poly banner with medieval barrel-crates and a sculpted Stormguard war banner.
  - Capped movement speed inside Starter Camp (`7.2 m/s`) so late-game maxed speed feels crisp and controllable around camp stations.
- **HUD Progress Display (`X / 65,340,285 BOARS`):**
  - Top-right counter now shows **slain / total** (`X / 65,340,285 BOARS`) alongside live Herd Evolution tier milestone progress (`Next Tier (T2): X / 5,000`) directly beneath it.
- **Original Fantasy Naming Cleanup:**
  - Replaced all remaining copyrighted zone/city references with original fantasy names (**Alderwood Frontier**, **Stormguard**) across the Title Screen, World Map, Inventory, Gear, Abilities, and Upgrades.
- **Weapon, Tool & Armor Model Calibration:**
  - Corrected hand grip positions, scales, and rotations for *Stone Hatchet*, *Ironwood Cleaver*, *Alderwood Emerald Waraxe*, *Rough Timber Pickaxe*, *Stormsteel Pickaxe*, *Spiked Boar-Club*, and *Blade of a Thousand Boars*.
  - Swapped models between *Spiked Boar-Club* ↔ *Stormguard War Mace*, *Wayfarer's Linen Hood* ↔ *Footman's Iron Helm*, *Riveted Steel Greaves* ↔ *Champion's Warplates*, and rotated the three chestplate models so visual progression matches tier prestige.

### Performance & Fixed
- **High-FPS Pooled Drop Manager & Spatial Registry (`WorldDropManager.cs`, `InteractableRegistry.cs`, #2, #28):**
  - Eliminated the severe FPS drop (~15 FPS after clearing ~1 km without looting) via object pooling, settled-kinematic drop physics, `78m` distance culling, drop caps (`140` carcasses / `140` resources), and zero-allocation interactable tracking.
- **No-Clip Ground Drops & Carcasses (#31):**
  - Isolated Player (Layer 8) and Ground Drops (Layer 9) physics collisions so you can sprint smoothly through piles of dead boars and dropped resources without snagging.
- **Wide Scoop Multi-Pickup Fix (#4):**
  - Fixed `[E]` Wide Scoop only collecting one dropped item at a time — a single `[E]` press now sweeps every carcass and resource stack within your scoop radius.
- **Meat Processor Output Pile Fix & Clean Visuals:**
  - Fixed the bug where the Meat Processor stalled at 1 meat drop until collected — it now spits out full piles of meat for satisfying batch collection, and removed the redundant floating 3D progress bar above the grinder.
- **Multi-Level-Up Audio Blast Fix (#9):**
  - Throttled simultaneous multi-level-up fanfares (`0.45s` cooldown + single event per XP grant) so mass kills never stack overlapping level-up sounds.
- **Pickaxe Cube Fallback Fix:**
  - Fixed pickaxes rendering as placeholder cubes by wiring the proper 3D timber and stormsteel pickaxe meshes and materials.

---

## [0.3.0] - 2026-12-27

### Added
- **Interactive World Map (`[M]`) & HUD Compass:**
  - Full scrollable/overview world map showing your live position, cleared boar/resource chunks, and Starter Camp beacon.
  - Top-center HUD compass pointing directly back toward Starter Camp with live distance readout.
- **Wayfarer's Hearthstone (`[H]` Camp Recall):**
  - Upgradable camp unlock allowing you to teleport straight back to Starter Camp on a cooldown (120s down to 30s at max rank, plus full stamina refill at Lv 2+).
- **Bulk Deposit All (`Bulk Chute & Drop Hopper`):**
  - Camp breakthrough upgrade enabling one-click `[E]` Deposit All for both loading boar carcasses into the Meat Processor and storing Meat, Wood, and Stone into the Storage Chest.
- **4-Class Tier-Gated Ability Talent Trees (`[U]` / `[K]` Everywhere Menu):**
  - Earn 1 Ability Point per character level-up (plus free full respec).
  - Four distinct class paths (*Vanguard*, *Shadowhand*, *Arcanist*, *Lightbringer*) where deeper tiers unlock based on points invested in that tree—rewarding specialization while allowing hybrid builds.
  - Combined two-tab `[U]` Character Menu holding both **Character Upgrades** and **Class Ability Trees** accessible anywhere in the world.
- **Classic RPG Paperdoll Inventory (`[I]` / `[B]`):**
  - Live 3D rotating `CharacterPreviewStudio` render inside the Inventory screen surrounded by all 10 RPG equipment slots (*Head, Neck, Chest, Back, Legs, Ring 1, Ring 2, Weapon, Wood Axe, Mining Pick*) plus live resource totals and full attribute breakdown.
- **Expanded 27-Item Gear Catalog & 4 Dedicated Camp Crafting Stations:**
  - **Camp Work Table:** Axes (*Stone Hatchet*, *Ironwood Cleaver*, *Elwynn Emerald Waraxe*), Pickaxes (*Rough Timber Pickaxe*, *Stormsteel Pickaxe*), and **4 Tiered Upgradable Backpacks** (*Woven Peasant Pack* -> *Explorer's Leather Pack* -> *Stormguard Campaign Pack* -> *Titan's Dimensional Pack*).
  - **Weapon Smithy (New Camp Building):** Dedicated freestanding medieval blade rack & grindstone station housing all boar-slaying weapons (*Spiked Boar-Club*, *Stormguard War Mace*, *Blade of a Thousand Boars*).
  - **Armor Smithy & Forge:** Upgradable station crafting visible real 3D Helms, Chestplates/Pauldrons, and Legplates/Greaves.
  - **Jeweler's Bench:** Upgradable station crafting Rings, Signets, and Necklaces (supporting two simultaneous rings + one necklace).
- **Tiered Backpack Progression & Warp-to-Bag Pickup:**
  - Backpacks enforce tiered crafting prerequisites (each tier requires the previous backpack as an ingredient) and automatically appear on your character's back.
  - Once a backpack is equipped, picked-up items warp directly into the backpack with a bounce animation instead of filling your hands.
- **Multi-Rank Upgradable Camp Buildings:**
  - Camp stations and camp utilities (Work Table, Weapon Smithy, Armor Forge, Jeweler's Bench, Golden Boar Totem starting at 1% + 1%/rank, Roasting Spit, Hearthstone, Satchel/Harness/Rig) can now be upgraded across multiple ranks.
- **Expanded Modern Settings Menu & Developer Tools (`F1` / `` ` ``):**
  - Expanded Settings with Graphics/Quality, Shadow Quality, Render Distance, FoV, Mouse Sensitivity, Invert Y, Display/Resolution/FPS Cap, VSync, Audio bus sliders (Master, Music, SFX, Ambient, UI), and Mute When Unfocused.
  - Expanded Dev Tools with live Level & Ability Point editors, Camp & Gear unlockers, direct Stat Overrides (Damage, Swing Speed, Yield, Move Speed, Carry, Crit, Zero Cooldown, Infinite Stamina, Time Scale), 24-hour Day/Night & lighting controls, music track cycling, nearby boar clear, and long-range world teleports.

### Changed
- **Real Sculpted Modular Character & Visible 3D Armor (Zero Primitives):**
  - Replaced the earlier character rig and primitive armor placeholders with the free URP **GanzSe Modular Character** (`216` sculpted skinned meshes) so every tier of Head, Chest/Pauldrons/Belt, and Legs/Boots visibly appears on your hero in real sculpted RPG geometry (*Unarmored Peasant* -> *Adventurer Leather* -> *Stormguard Blue & Steel Footman* -> *Grand Marshal Gilded Plate*).
  - Hair automatically hides whenever headgear is equipped to prevent clipping.
- **Permanent Non-Respawning Trees & Rocks:**
  - Trees and rocks no longer respawn—cleared land around camp stays permanently open and is persisted per save slot via sparse bitset registries alongside the 65,340,285 boars.
- **Extended Long-Range Draw Distance:**
  - Massively expanded streaming chunk visibility and far-ground rendering so distant Elwynn-inspired forest trees, rocks, and boar herds remain visible across the horizon at ~57+ FPS.
- **Classic Fantasy / Medieval World Props & UI Overhaul:**
  - Overhauled camp visuals with medieval pavilion tent, stacked camp barrels, classic treasure chest (`Mesh_Chest_01_PBR`), butcher's mill meat grinder, 3D roasted ham drops, Stormwind-inspired camp banner, and dark-gold WoW-inspired UI styling across HUD, Inventory, Character, Map, Tent, and Crafting menus.
- **Tent Menu Scope:**
  - Pressing `[E]` at the Camp Tent now opens **Camp Upgrades & Buildings** only; Character Upgrades live exclusively inside the `[U]` menu alongside Class Ability Trees.
- **Dynamic Crafting Station Titles:**
  - Each crafting station menu now dynamically displays its exact station header, subtitle, rank, and hotbar hint (**CAMP WORK TABLE**, **WEAPON SMITHY**, **ARMOR FORGE**, **JEWELER'S BENCH**).

### Audio
- **Complete Fantasy RPG Audio & Music Overhaul:**
  - Replaced all early synthetic/8-bit placeholder sounds (including the loud storage beep) with authentic medieval RPG audio: Tavern music inside Starter Camp crossfading smoothly into heroic orchestral forest themes outside camp, wooden chest & coin-sack deposits, leather gear equip rustles, magical backpack-warp chimes, blacksmith anvil strikes, hearthstone teleport, and golden level-up fanfare.
- **Context-Accurate Combat & Gathering SFX:**
  - Hit audio now dynamically matches both target type and equipped weapon/tool:
    - Bare fists on Boars play meaty flesh punches (instead of sword slashes); bare fists on Trees/Rocks play dull wood/stone thuds.
    - *Spiked Boar-Club* plays a wooden club smash; *Stormguard War Mace* plays a heavy iron mace impact; *Blade of a Thousand Boars* plays a crisp sword slash.
    - Axes play sharp wood chops; Pickaxes play stone mining clinks.
- **Automated Loudness Calibration:**
  - Startup soft-knee RMS/Peak auto-mastering balances all SFX, UI, ambience, and music clips cleanly with zero clipping.

### Fixed
- **Walking Animation Gliding & Character Floating:**
  - Built a dedicated Humanoid `ModularHeroController.controller` with verified continuously looping locomotion clips (`Idle`, `Walk`, `Run`, `Sprint`, `Jump`) and grounded the `CharacterController` flush to terrain (`Y = 0.00m`) so walking never stalls into gliding and the hero never floats.
- **Punching & Weapon Swinging Animations:**
  - Upgraded unarmed attacks into an alternating left/right boxing jab-cross with torso twist and opposite-hand guard.
  - Equipped weapons and tools now trigger alternating real Humanoid weapon swing animations (`WeaponSwing1` / `WeaponSwing2`) scaled to attack speed instead of punching.
- **`[ESC]` Menu Priority Bug:**
  - Centralized `[ESC]` handling in `PlayerInteractor` so pressing `[ESC]` in any crafting station, Tent, Inventory, Character, Map, or Dev Tools menu cleanly closes that menu instead of immediately opening the Pause menu on the same frame.
- **Sideways Camp Tent:**
  - Corrected `Tent_03`'s Z-up import rotation (`Euler(-90, 0, 0)`) so the tent stands upright with its awning entrance facing directly toward the Starter Campfire.
- **Backwards Woven Peasant Backpack:**
  - Fixed the `180°` Y-axis orientation bug across all 4 backpacks so every backpack sits cleanly facing outward on the character's back.
- **Unity Console & Shader Warnings:**
  - Eliminated the `Polyart/Dreamscape/Tiling` shader warning and `PlayerVitals.punchStaminaCost` compiler warning; verified **0 console errors and 0 warnings** in both Editor and standalone Windows build.

---

## [0.2.0] - 2026-12-27

### Added
- Expanded world to a seamless 23.16 km x 23.16 km chunk-streamed frontier holding exactly **65,340,285 finite wild boars** with sparse bitset persistence.
- Title Screen with New Game, Load Game (3 independent save slots), Settings, and Exit.
- Pause Menu (`[ESC]`), Day/Night cycle controller, and initial in-game Dev Tools console (`F1`).
- Minimal HUD (`#10` layout) with top-left icon resource counters and remaining boar counter.
- Standalone WPF Desktop Game Launcher (`Launcher/GameLauncher.exe`) with desktop shortcut.

---

## [0.1.0] - 2026-12-26

### Added
- Stylized 3D art baseline with rolling terrain, dense finite boar herds, trees, and granite rocks.
- Manual pick-up (`[E]`) and toss (`[Q]` / RMB) physical hauling loop: kill boar -> carry carcass to Meat Processor -> collect meat -> deposit into Storage Chest.
- Carry capacity progression and early breakthrough upgrades.

---

## [0.0.1] - 2026-12-24

### Added
- Initial Unity 6000.7.1f1 URP project setup (`MainCamp.unity`), Starter Camp (Tent + Campfire), passive boars, trees, rocks, stamina loop, initial character/camp upgrades, and Work Table crafting.
