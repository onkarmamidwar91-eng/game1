# Kurukshetra: Clash of Heroes — Device Transfer & Resume Guide

## Backup Contents
- **84 C# scripts** (`Assets/Scripts/` + `Assets/Editor/Kurukshetra/`)
- **55 Blender `.fbx` models** (`Assets/Art/Models/`) + `.blend` sources & PNG renders (`BlenderSource/`)
- **10 `.wav` SFX & music clips** (`Assets/Audio/`)
- **Input System Actions** (`Assets/Settings/KurukshetraControls.inputactions`)
- **Unity 6 URP configuration** (`Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/`)
- **Balance & QA Report** (`Docs/BalanceAndQAReport.md`)

## How to Resume on Your New Device
1. Install **Unity Hub** and **Unity 6 (LTS)** (e.g., `6000.0.x LTS` or `6000.x`) with **Windows Build Support** (and **Android Build Support** if building for mobile).
2. Extract `KurukshetraClashOfHeroes` from the backup `.zip` into a short local path outside OneDrive (for example, `C:\UnityProjects\KurukshetraClashOfHeroes` or `D:\UnityProjects\KurukshetraClashOfHeroes`).
3. In **Unity Hub → Projects → Add → Add project from disk**, select the `KurukshetraClashOfHeroes` folder and open it.
4. Wait for Unity to import packages (`Universal RP`, `Input System`, `UGUI`) and compile scripts.
5. In Unity's top menu bar, run:
   - **`Tools > Kurukshetra > Build Everything (Data + All Scenes)`**
   - **`Tools > Kurukshetra > Run Full Verification Suite`**
6. Check the **Console** for any errors, bake **NavMesh** in `Battlefield`, `Chakravyuha`, `KarnaDuel`, and `LakeShoreArena`, and press **Play** starting from `Assets/Scenes/Boot.unity`.
