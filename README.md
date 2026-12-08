# CGVR Lab EL — Smart Factory Sorting Simulation

A Unity simulation of a smart factory cell built for the CGVR lab. Colourful blocks travel on a conveyor, pass through a scanner gate, and are sorted by a robot arm into bins — driven by sorting rules and customer orders.

## Screenshots

| Overview | Scanner gate |
|---|---|
| ![Factory overview](docs/screenshots/01-overview.png) | ![Scanner identifying a block](docs/screenshots/02-scanner.png) |

| Robot arm sorting | Orders & statistics |
|---|---|
| ![Robot arm carrying a red sphere to the red bin](docs/screenshots/03-robot-arm.png) | ![Customer orders and sorting statistics](docs/screenshots/04-orders-and-stats.png) |

## How it works

1. **Spawn** — blocks (cube / sphere / cylinder, red / green / blue, small / medium / large) are randomly spawned onto the conveyor.
2. **Scan** — the scanner gate pauses the belt and labels the block with its attributes (and flags defective blocks).
3. **Route** — blocks matching an open customer order are picked; unneeded/defective blocks go to the **Reject** belt, surplus blocks to the **Overflow** belt, via diverter paddles.
4. **Sort** — the robot arm picks the block and drops it into the bin selected by the active rule (by **Colour**, **Shape**, or **Size**).
5. **Orders** — customer orders arrive with deadlines. Delivering the right blocks on time scores points; late orders fail.

## Controls

Runtime UI (top-left panel):

- Sliders for conveyor speed, arm speed, and spawn interval
- **Sort by:** Colour / Shape / Size
- Auto sorting (orders) toggle — turn off for manual arm control
- **Reset Factory** button

The top-right panel shows live statistics: successful/wrong sorts, rejected, overflowed, and arm hits. The bottom-left panel tracks open customer orders and score.

## Running it

**Requirements:** Unity **6000.6.4f1** (see `ProjectSettings/ProjectVersion.txt`), Universal Render Pipeline.

1. Clone the repo and open `CGVR-LAB-EL/` in Unity Hub with Unity 6000.6.4f1.
2. Open the scene `Assets/SortingFactory.unity`.
3. Press **Play**.

A prebuilt Windows executable is also available (`../build/CGVR-LAB-EL.exe` in the lab folder) — just run it, no Unity needed.

## Project structure

```
Assets/
  SortingFactory.unity        Main scene
  Scripts/                    Gameplay code (see below)
  Prefabs/SortingBlock.prefab Block prefab
  Materials/                  Block, conveyor, robot, and floor materials
  Settings/                   URP render pipeline settings
```

Key scripts in `Assets/Scripts/`:

| Script | Role |
|---|---|
| `BlockSpawner` / `BlockInfo` / `SortableBlock` | Spawn blocks and store colour/shape/size/defective attributes |
| `Conveyor` | Moves blocks along the belt, supports side-belt routing |
| `ScannerGate` | Pauses the belt, animates the scan laser, labels the block |
| `DiverterPaddle` | Routes rejected/overflow blocks onto the side belts |
| `RobotArm` / `ArmCollisionDetector` | 4-joint arm poses, gripper, and arm-hit detection |
| `SortingController` | Pick-and-place cycle, bin selection, sorting statistics |
| `RuleManager` / `SortRule` | Colour/shape/size sorting rules |
| `OrderManager` | Customer orders, deadlines, scoring |
| `FactorySettings` | Central tunable parameters (speeds, weights, physics, orders) |
| `FactoryRuntimeUI` / `MatrixDisplay` / `BinZone` / `TableSurface` | HUD, in-world labels, bin and table surfaces |

## Tech stack

- Unity 6000.6.4f1, C#, Universal Render Pipeline (URP)
- Unity Input System, TextMeshPro (via uGUI)
- Physics-based block carrying, gripping, and bin collision
