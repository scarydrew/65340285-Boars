# 65,340,285 Boars

> *One peasant. Bare fists. An endless sea of 65,340,285 wild boars.*

An incremental 3D action-RPG and camp-builder inspired by classic fantasy MMOs and clearing-style incremental games, built in **Unity 6 (6000.7.1f1 URP)**.

Start unarmored in a tiny forest clearing with a tent and a campfire. Punch boars, chop trees, smash rocks, haul carcasses through your camp's meat processor, unlock massive carrying & clearing breakthroughs, spec into 4 class talent trees, forge visible 3D armor and legendary weapons, and permanently clear the entire 23.16 km frontier.

---

## Current Version

- **Latest Release:** `v0.3.0` — see [CHANGELOG.md](CHANGELOG.md) for the full list of features, overhauls, and fixes.

---

## Core Gameplay Loop

1. **Gather & Hunt:** Punch boars, fell permanent non-respawning trees, and shatter granite rocks across a seamless chunk-streamed forest.
2. **Haul & Process:** Manually pick up boar carcasses (`[E]`), load them into the Camp Meat Processor, and store Meat, Wood, and Stone in the Camp Storage Chest (later upgraded with **Warp-to-Bag Backpacks** and **Bulk Deposit All**).
3. **Expand Starter Camp (`[E]` at Tent):** Build and upgrade the **Camp Work Table**, **Weapon Smithy**, **Armor Forge**, **Jeweler's Bench**, **Wayfarer's Hearthstone**, **Golden Boar Totem**, and carrying breakthroughs.
4. **Power Up Anywhere (`[U]` / `[I]` / `[M]`):**
   - **`[U]` / `[K]`:** Character Upgrades & 4-Class Tier-Gated Ability Trees (*Vanguard*, *Shadowhand*, *Arcanist*, *Lightbringer*).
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

## Tech Stack

- **Engine:** Unity `6000.7.1f1` (Universal Render Pipeline)
- **UI:** Unity UI Toolkit (`PanelRenderer`, UXML/USS)
- **Camera & Input:** Cinemachine 3.x + Unity Input System
- **Persistence:** 3 independent save slots with sparse bitset registries for all 65,340,285 boars, trees, and rocks
- **Launcher:** Standalone WPF Desktop Launcher (`Launcher/`)

---

## Tracking Upcoming Ideas, Tweaks & Bugs

Upcoming ideas, balance adjustments, visual tweaks, and bugs are tracked in **[GitHub Issues](../../issues)**. Use the built-in Issue templates (*Idea / Tweak* or *Bug Report*) to log items anytime for future sessions.
