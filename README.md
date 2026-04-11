# Level Unbound

A third-person action RPG built in Unity where players fight through adaptive wave-based dungeons, level up a stat-driven character, and build a shadow army from fallen enemies.

## Running the project

Open the project in Unity 2023 LTS. Set the build target to WebGL in Build Settings. Load `Assets/Scenes/MainMenu.unity` and press Play.

## Directory structure

```
Level Unbound/
├── Assets/
│   ├── Scenes/               All playable scenes (MainMenu, Village, Training, Castle, Inferno)
│   ├── Scripts/              All C# game code
│   │   ├── FSM/              Player movement states (13 concrete states)
│   │   ├── UI/               All UI components and inventory panels
│   │   ├── EditMode Tests/   NUnit tests that run without a scene
│   │   └── PlayMode Tests/   Integration tests requiring game simulation
│   ├── MyPrefabs/            ScriptableObject assets (enemies, weapons, abilities, waves, chests)
│   ├── Settings/             URP render pipeline configs
│   └── [vendor folders]      Imported third-party assets
├── documents/                Project reports, diary, formal write-ups
├── Packages/                 Unity package manifest
└── ProjectSettings/          Unity project configuration
```
