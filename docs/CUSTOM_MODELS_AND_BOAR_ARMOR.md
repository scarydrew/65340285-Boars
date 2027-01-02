# Free Custom Models, Tiered Boar Armor, Textures & Animations Guide

Everything below is **100% free forever** — zero subscriptions, zero AI credits, zero watermarks.

---

## 1. Your Installed Free Tool Stack

| Tool | What You Use It For | Location |
|---|---|---|
| **BoarsModelStudio.exe** | Your standalone 3D Model & Animation Studio — view Hero & Wild Boar in 3D, toggle Skin/Clay/Wireframe/Skeleton/Sub-Meshes, click Walk/Run/Attack clips, adjust every bone & animation part with sliders, prototype **Tiered Boar Armor** live on the Wild Boar, and sync live with Antigravity MCP! | `c:\AIProjects\Incremental\BoarsModelStudio.exe` |
| **Blender 4.5 LTS** | 3D modeling, sculpting, UV unwrapping, 3D texture painting, PBR map baking, rigging/weight-transfer onto both the **Wild Boar** AND **Hero** skeletons, and custom keyframe animation | Start Menu → *Blender 4.5 LTS* |
| **Krita 5.3.5** | Hand-painted stylized RPG textures (boar hide, iron barding, bone spikes, glowing runes, UI icons) with wrap-around tile painting | Start Menu → *Krita* |

Optional 100% free libraries:
- **Poly Haven** (`https://polyhaven.com`) & **AmbientCG** (`https://ambientcg.com`) — CC0 PBR materials (forged steel, leather, obsidian, gold, wood).
- **Mixamo** (`https://www.mixamo.com`) — Free Humanoid animations (export `.fbx` without skin → retarget onto your Hero in Unity).

---

## 2. Making Tiered Armor ON Higher-Tier Wild Boars (T2–T5)

We already exported your exact Unity Wild Boar (with its full 30-bone skeleton, `Mobile_Albedo.png` texture, and all 8 real animations) right to:
`Tools/TuningStudio/models/Wild_Boar.glb`

### Step A — Prototype & Size It First in `BoarsModelStudio.exe`
1. Open **`BoarsModelStudio.exe`** and click **🐗 Wild Boar** in the top bar.
2. Click **`Walking`**, **`Run`**, or **`Attack_Charge_Gore`** along the bottom timeline.
3. Open the **🐗 Boar** tab on the right, turn on **Equip Armor**, and click **`T2 Hide & Bone`**, **`T3 Ironhide`**, **`T4 Obsidian`**, **`T5 Dread Gold`** to preview animated barding, brow plates, metal tusk guards, and war-spikes moving live with the Wild Boar's skeleton!

### Step B — Sculpt Custom Boar Armor in Blender 4.5 LTS (100% Free)
1. Open **Blender 4.5 LTS** → `File → Import → glTF 2.0 (.glb/.gltf)` → select:
   `c:\AIProjects\Incremental\Tools\TuningStudio\models\Wild_Boar.glb`
2. You now have the **exact Wild Boar mesh + 30-bone Armature** (`Head`, `Neck`, `Chest`, `Spine1`, `Spine`, `Hips`, `Jaw`, `Tail1..5`, legs) AND all 8 animations!
3. Build modular **Tiered Boar Armor** pieces right on top of the boar:
   - **Rigid bone-mounted pieces (fastest & cleanest — zero weight painting!):**
     - **Armored Brow / War-Helm & Metal Tusk Caps** → align over `Head` bone.
     - **Shoulder Pauldrons & Front Chest Plate** → align over `Chest` bone.
     - **Segmented Spine Plates & Spikes** → align over `Spine1` and `Spine` bones.
     - Export each rigid piece separately (or as a group per bone) as `.glb` or `.fbx` (`Selected Objects`, `Apply Scalings: FBX All`, `-Z Forward`, `Y Up`).
   - **Skinned flexible armor (full body leather/chainmail barding):**
     - Model snugly over `WildBoar_Mesh` (~1–2 cm outside the fur).
     - Select `WildBoar_Mesh`, `Shift`-click your new armor → **Weight Paint** → `Weights → Transfer Weights` (`Nearest Face Interpolated`, `By Name`) → `Ctrl+P` to the Wild Boar Armature (`With Empty Groups`).
     - Hit **Spacebar** in Blender to watch your custom armor bend smoothly during `Walking`, `Run`, and `Attack_Charge_Gore`!
4. **Preview Instantly in `BoarsModelStudio.exe`:**
   - Export as `.glb` and **drag-and-drop it straight onto the 3D viewport** in `BoarsModelStudio.exe` to inspect textures, wireframe, skeleton, and animations!
5. **Drop Into Unity:**
   - Save finished files in `65340285Boars/Assets/Art/Custom/WildBoarArmor/` (e.g. `BoarArmor_T3_Ironhide.fbx`, `BoarArmor_T4_Tusker.fbx`, `BoarArmor_T5_Warboar.fbx`) and tell **Antigravity**: *"Mount these tier armor pieces onto `BoarEntity` for Tiers 3–5!"*

---

## 3. Making Boar-Themed Armor FOR the Hero (Skull Helm, Tusk Pauldrons, Boarhide Chest)

1. Open **Blender 4.5 LTS** → `File → Import → FBX` → load:
   `65340285Boars/Assets/PaidAssets/StylizedWarrior_02/BaseMesh/SK_Warrior_02.fbx`
   *(Tip: You can also import `Tools/TuningStudio/models/Wild_Boar.glb` into the same scene to kitbash its skull/tusks onto the Hero's head or shoulders!)*
2. For **Boar Skull Helm / Tusk Pauldrons / Shields / Weapons**: sculpt right on top of the Hero mannequin, export the piece alone as `.fbx` into `65340285Boars/Assets/Art/Custom/HeroBoarArmor/`.
3. For **Boarhide Chestplate / Fur Pelt / Gloves / Boots**: model over `SK_body`, transfer weights from `SK_body` (`Nearest Face Interpolated`, `By Name`), parent to the Hero Armature, and export `.fbx` (Mesh + Armature, uncheck *Add Leaf Bones*).
4. Drop into `BoarsModelStudio.exe` to inspect, then ask **Antigravity** to wire it into `HeroEquipmentVisuals.cs` & `SceneBuilder.cs`!

---

## 4. Free Stylized Texturing (Blender + Krita)

1. In Blender: select your armor mesh → **UV Editing** → `U → Smart UV Project` (margin `0.02`).
2. Switch to **Texture Paint** → create a `2048x2048` Base Color image → paint base leather/iron/bone tones directly onto the 3D model.
3. Save the PNG → open in **Krita** → paint crisp stylized highlights, fur strokes, scratches, rivets, and glowing tier runes → save.
4. *(Optional Pro Detail)* Bake **Normal** & **Ambient Occlusion** maps from a sculpted high-poly version onto your low-poly game mesh right inside Blender (`Cycles → Bake`), 100% free.

---

## 5. Free Custom Animations

- **In `BoarsModelStudio.exe` (Zero Blender Needed):** Click `Walk`, `Run`, `Attack`, etc., sculpt every body part's posture/lean/twist/amplitude live with sliders, save a preset, and ask **Antigravity** to bake it into Unity!
- **In Blender 4.5 LTS:** Open `Hero_Warrior.glb` or `Wild_Boar.glb` → **Animation** tab → **Pose Mode** → keyframe (`I`) new attacks/idles → export `.fbx` / `.glb` → drag-and-drop into `BoarsModelStudio.exe` to inspect, then ask **Antigravity** to wire it into Unity's Animator!
