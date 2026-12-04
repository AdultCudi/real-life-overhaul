# `Scripts/Camera`

The third-person camera on foot (driving the game's own pedestrian camera), the chase camera when driving, the crosshair, and standing aside when another author's mod drives the camera.

## Read first

- `ThirdPersonCamera.cs`: the camera on foot and mouse look.
- `ChaseCamera.cs`: the camera behind the car.
- `CameraYield.cs`: standing aside for the game's own camera moments and for other mods.
- `BridgeHold.cs`: the bridge the player is on (its road, and for a person on foot or a bike its pavement and ramp too) kept in sight under the close cameras, and on foot under any camera.

## Documentation

How it works, its rules and its tests: [the folder map](../../../../../docs/reference/folder-map.md).
How the code is laid out, and how features meet: [Architecture](../../../../../docs/reference/architecture.md).

Maintained by the Real Life Overhaul maintainer.
