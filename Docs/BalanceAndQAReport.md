# Kurukshetra: Clash of Heroes — Weapon Balance Table & QA Report

## 1. Weapon Balance Table

| Weapon | Hero | Light Dmg | Heavy / Charged Dmg | Approx. Attack Speed | Est. Light DPS | Range (m) | Stamina Cost (Heavy / Special) | Special Cooldown | Special / Passive Notes |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **Gandiva** | Arjuna | 20 | 60 (1.2 s draw) | 1.1x | ~22–49 | 35.0 | 15 / 15 | 8 s | Rapid Volley: 5 arrows in 1 s (`100` total dmg) |
| **Vijaya** | Karna | 18 | 48 (0.9 s draw) | 1.3x | ~23–52 | 35.0 | 15 / 25 | 10 s | Surya Shot pierces 4 targets (`70` dmg); Kavach-Kundal 50% DR until 3 heavy hits |
| **Gada** | Bhima | 25 | 80 (3 m AoE slam) | 0.85x | ~21–35 | 3.0 | 30 / 20 | 12 s | Whirlwind 1.5 s (`15`/tick, shield break); Rage `+30%` dmg for 10 s |
| **Vasavi Shakti** | Karna | — | 400 (2 s charge) | 1-use | Burst | 40.0 | 0 | 1 / battle | **Outlier (Intentional):** Guaranteed 400 dmg single-use divine spear; Dharma penalty on regular foes |
| **Chariot Wheel** | Abhimanyu | 22 | 50 out + 30 back | 1.25x | ~27 | 2.5 (12 m throw) | 15 / 15 | 6 s | 70% frontal block + 0.2 s parry stun; Last Stand `<25%` HP |
| **Khadga** | Nakula | 14 | 35 (Dash Slash) | 1.6x | ~22–38 | 2.0 (7 m dash) | 10 / 15 | 7 s | Dodge-cancelable 4-hit combo; perfect-dodge counter (`28` dmg) |
| **Bhala** | Yudhishthira | 20 | 55 (3-target lunge) | 1.0x | ~20–30 | 2.5 | 15 / 0 (20 Dharma) | 15 s | Dharma Ward heals + shields; Dharmaraja `+25%` gains / `-25%` losses |

### Balance Review Notes & Suggestions
- **Outlier 1 — Vasavi Shakti (`400` dmg):** Intentionally massive single-use burst per battle; mitigated by 2 s charge and Dharma loss if spent on non-elite targets.
- **Outlier 2 — Bhima's Gada Heavy Slam (`80` dmg AoE, `30` stamina):** High burst in crowds, balanced by slower `0.85x` speed and high `30` stamina cost. Consider verifying in Play mode whether `30` stamina allows 2 slams back-to-back with `18/s` stamina regen.
- **Outlier 3 — Abhimanyu's Chariot Wheel Throw (`50 + 30 = 80` total, `6 s` CD):** If both outgoing and returning hits connect reliably on a boss, `80` dmg every 6 s is strong. Recommend playtesting return hitbox radius (`0.75 m`) in `KarnaDuel` / `Chakravyuha`.

---

## 2. Project Readiness & Verification Status

### Complete (Generated & Verified in Filesystem / Blender)
- **Blender 3D Assets (50 `.fbx` models):** All menu props, 7 weapons (+ variants & arrows), 3 astras, 11 scene environments/modular kits, 6 playable hero meshes, and 3 enemy archetype meshes exported under triangle budgets and visually checked via EEVEE renders.
- **Audio Assets (10 `.wav` files):** Procedural SFX (`SFX_BowRelease`, `SFX_HitImpact`, `SFX_GadaSlam`, `SFX_SwordSlash`, `SFX_Brahmastra`, `SFX_Pashupatastra`, `SFX_Shankh`) and seamless loops (`Music_MenuTheme`, `Music_Battlefield`, `Music_GitaInterlude`) in `Assets/Audio/`.
- **C# Gameplay & Editor Architecture:** Core framework, Input System (`KurukshetraControls.inputactions`), Weapon/Astra system + 7 weapons + 3 astras, Third-Person Player/Camera, NavMesh EnemyAI, WaveSpawner, Object Pooling (`ProjectilePool`), DialogueUI, StoryManager, 18 `DayData` generator, original Act I–III `DialogueData`/`ChapterData` generator, Prefab/Audio wiring builder, and Editor scene builders for all scenes + `Credits`.

### Pending Unity 6 Installation (Not Yet Run)
- Unity C# compilation and Console warning/error check.
- Running `Tools > Kurukshetra > Build Everything (Data + All Scenes)` inside Unity 6.
- Baking NavMesh surfaces in `Battlefield`, `Chakravyuha`, `KarnaDuel`, and `LakeShoreArena`.
- Play-mode acceptance testing, 60 FPS profiling, and keyboard/mouse/gamepad verification across all scenes.
