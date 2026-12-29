# Changelog

All notable changes to **65,340,285 Boars** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
