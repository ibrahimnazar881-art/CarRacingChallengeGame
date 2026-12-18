# Scripts overview (Assets/Scripts)

| Script | Responsibility |
|---|---|
| GameInput | Reads keyboard input (new Input System or legacy). Actions: throttle, steer, brake, nitro, pause |
| CarController | Rigidbody2D car physics, lateral grip, nitro multiplier, engine pitch |
| NitroController | Nitro energy drain/regeneration, flame visual |
| CarHealth | Health, impact based collision damage, death event |
| ObstacleController | Damage value and hit flash for cones, barriers, walls |
| Coin / NitroPickup | Collectibles (trigger colliders, animated) |
| CoinCollector | On the car; detects collectibles and reports score |
| Checkpoint | Trigger across the road, reports its index to LapManager |
| LapManager | Ordered checkpoint logic, lap counting, race completion event |
| RaceManager | State machine (Countdown, Racing, Paused, Finished), timer, score, win/lose, restart, scene changes |
| GameUIManager | HUD (speed, score, health, lap, timer, nitro), countdown, lap banner, pause menu |
| MainMenuUI / ResultsUI | Menu and results screens |
| GameSession | Static result data passed between scenes |
| AudioManager | Persistent SFX and engine loop, master volume |
| CarCameraFollow | Smooth follow camera with speed zoom |
| Editor/ProjectBuilder, Editor/TrackBuilder | One-click generation of prefabs, animations, scenes, UI and the circuit |
