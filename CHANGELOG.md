# Changelog

All notable changes to **65,340,285 Boars** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
