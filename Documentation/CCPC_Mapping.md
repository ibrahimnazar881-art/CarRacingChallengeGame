# CCPC mapping (draft, verify against your final build)

Only claim what you can demonstrate in the viva. Collect the supporting evidence listed in the last column.

| Selected CCPC | Problem / challenge | Implemented solution | Supporting evidence to collect |
|---|---|---|---|
| CCPC8 - Interdependence | Controls, physics, collisions, scoring, timer, health and game states all affect each other (e.g. a hit lowers health, health 0 ends the race, the race end freezes input and loads Results) | Event-driven architecture: CarController, CarHealth, NitroController, CoinCollector, LapManager feed RaceManager (state machine), which drives GameUIManager and GameSession | System diagram, scripts RaceManager/CarHealth/LapManager, gameplay video of win and lose |
| CCPC2 - Depth of Analysis Required | Reliable lap progression: the player must not gain laps by shortcutting, reversing over the line or re-crossing a checkpoint. A visually drawn track also cannot be guaranteed drivable | Ordered checkpoint algorithm in LapManager (expected index, wrap-around, spawn behind the line); track generated from a closed spline so road, kerbs, barriers and checkpoints share one centerline; curvature check warns about too-tight corners | LapManager.cs, TrackBuilder.cs, Console output of the curvature check, test log of shortcut/reverse attempts |
| CCPC1 - Range of Conflicting Requirements | Professional-looking visuals versus performance and simplicity | Track merged into a few vertex-coloured meshes instead of thousands of sprites; collectibles disabled rather than destroyed; HUD refreshed at 20 Hz; no per-frame allocations in physics code | Unity Profiler / Stats screenshots, draw-call count, frame-rate note |

(CCPC8 and CCPC2 are the strongest. Use CCPC1 only if you capture profiler evidence.)
