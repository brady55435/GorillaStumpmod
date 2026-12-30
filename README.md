# StumpMirror (GorillaStumpmod)

Restores the classic OG Gorilla Tag mirror in Stump with a live reflection camera and solid colliders.

## Features

- **Classic OG Mirror Model:** Embeds the original wooden mirror model and texture as a Unity 6 AssetBundle (`Assets/stump_mirror`).
- **Live Reflection:** Renders a real-time `512x1024` `RenderTexture` reflection tuned for Stump (`100` FOV, `0.7` aspect).
- **Stump Placement:** Spawns inside Stump at `(-64.4, 11.4, -81.5)` rotated `(358.5472, 295.2838, 0.8)`.
- **Solid Colliders:** Adds `BoxCollider`s to the mirror frame, stand, and glass without affecting any other objects in Stump.

## Installation

1. Download `StumpMirror.dll` from [Releases](https://github.com/brady55435/GorillaStumpmod/releases).
2. Place `StumpMirror.dll` into `Gorilla Tag\BepInEx\plugins\StumpMirror\`.
3. Launch Gorilla Tag.

## Building from Source

1. Update `<GamePath>` in `StumpMirror.csproj` if your Gorilla Tag installation is in a different directory.
2. Build in Release mode:

```powershell
dotnet build StumpMirror.csproj -c Release
```
