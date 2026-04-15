# Level Unbound

A third person action RPG built in Unity where players fight through adaptive wave-based dungeons, level up a stat-driven character, and build a shadow army from fallen enemies.

## Running the project

**Play in browser (no setup):** https://mrzarrar.itch.io/lvlunbound

**Desktop executable:** Download `Builds/LVLUnboundMac.zip`, unzip, and run the app on macOS 13+.

**From source:** Open the project in Unity 6 (6000.2.6f2) via Unity Hub. Load `Assets/Scenes/MainMenu.unity` and press Play.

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
│   └── Settings/             URP render pipeline configs
├── Builds/                   Pre-built executables (LVLUnboundMac.zip)
├── documents/                Project reports and formal write-ups
├── diary.md                  Development diary 
├── README.md                 This file
└── ProjectSettings/          Unity project configuration
```
