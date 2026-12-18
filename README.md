# Car Racing Challenge

A 2D top-down arcade racing game built with **Unity 6** and **C#** for the *Game Programming Using Unity* final semester project (Riphah International University).

Complete three laps on the circuit before the countdown reaches zero. Collect coins, grab nitro pickups, avoid cones and barriers, and keep your car's health above zero.

## Features
- Procedurally generated closed circuit (Catmull-Rom spline): asphalt, red/white kerbs, edge and centre lines, start/finish line, barriers, grandstand, signs, trees and bushes
- Arcade car physics on `Rigidbody2D` (acceleration, reverse, steering, handbrake drift, nitro boost)
- 8 ordered checkpoints, lap tracking that cannot be cheated by shortcuts or reversing
- Coins and score, health and collision damage, nitro energy, countdown timer
- Racing HUD, main menu (Play / Instructions / Settings / Exit), pause menu, Victory and Game Over screen
- Original generated sprites and sound effects (no third-party assets)

## Controls
| Key | Action |
|---|---|
| W / Up | Accelerate |
| S / Down | Reverse |
| A / Left, D / Right | Steer |
| Space | Brake / drift |
| Shift | Nitro |
| Esc | Pause |

## Setup (important)
This repository contains the **Assets** folder only. To run it:
1. In Unity Hub create a new project with Unity 6 using the **Universal 2D** template (or "2D (Built-in Render Pipeline)"). Name it `CarRacingChallenge`.
2. Close Unity. Copy this repository's `Assets` folder into the new project (merge/overwrite).
3. Open the project. Wait for compilation, then use the menu **Racing > 1. Build Entire Project**. This creates the prefabs, animations, scenes, UI and Build Settings.
4. Open `Assets/Scenes/MainMenu.unity` and press Play.
5. **Racing > 3. Validate Requirements** prints a requirements summary. **Racing > 2. Build Windows Executable** creates `Builds/Windows/CarRacingChallenge.exe`.

If you want to regenerate the art/audio: `python Tools/generate_assets.py` (needs pillow and numpy).

## Technologies
Unity 6, C#, Unity UI (uGUI), Unity Input System (with legacy fallback), Rigidbody2D / Collider2D physics, Animator, Python (asset generation).

## Documentation
See the `Documentation` folder: scripts overview, CCPC mapping, testing checklist, report outline and LinkedIn post draft.

## Screenshots
_Add screenshots here after running the game (menu, gameplay, pause, results)._
