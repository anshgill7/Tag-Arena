# Tag Arena

![Unity 6](https://img.shields.io/badge/Unity-6000.6.10f1_(URP)-000000?style=flat-square&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/Language-C%23-239120?style=flat-square&logo=csharp&logoColor=white)
![Netcode](https://img.shields.io/badge/Multiplayer-Unity_Netcode_%2B_Relay-1B365D?style=flat-square)
![Custom AI](https://img.shields.io/badge/Bot_AI-Zero--GC_3D_A*-0E6E87?style=flat-square)

**3D First-Person Arena Tag Game with Custom Zero-GC 3D A\* Bot AI and Online Multiplayer (Unity 6 · URP · C#)**

Tag Arena is a fast-paced 3D arcade tag game built in **Unity 6 (`6000.6.10f1`, URP)** and **C#** across **32 modular scripts**. Players can compete solo against custom A\* pathfinding bots or host online multiplayer lobbies using **Unity Netcode for GameObjects** and **Unity Relay** across four themed 3D arenas and multiple game modes (**Classic 1v1**, **Freeze Tag**).

---

## Core Gameplay & Engineering Highlights

### 1. Movement, Dynamic Camera & Game Feel
- **`FirstPersonController.cs`**: `CharacterController`-based locomotion with walk/sprint/stamina, jumping, vaulting, gravity tuning, head-bob/camera roll, and dynamic **URP Post-Processing** (`Vignette`, `MotionBlur`, `ChromaticAberration`).
- **`MenuCameraOrbit.cs` & `GameFeelDirector.cs`**: Smooth orbital arena showcase camera for menus plus pooled particle burst effects (`maxParticles = 160`) and tactile feedback rings.

### 2. Trigger-Based Arcade Mechanics & Prefabs
- **`PickupItem.cs`**: Respawning trigger-collider collectables supporting **Runner Coins** (+100 pts with rotating/bobbing animation and cooldown respawn) and **Chaser Special Abilities** (Speed Surge, traps).
- **`FloorTrap.cs`**: Deployable slow-effect floor hazard (`OnTriggerEnter`, duration & slow multiplier, automatic cleanup).
- **`JumpPad.cs` & `HidingPod.cs`**: Vertical velocity boost pads supporting both player and AI bot launches, plus interactive arena hiding pods.

### 3. Custom Zero-GC Multi-Layer 3D A\* Bot AI
- **`ArenaNavGrid.cs` (634 lines)**: Custom multi-layer 3D navigation graph built directly from arena geometry and ramp colliders—supporting ground floors, elevated platforms/bridges/balconies, and bidirectional ramp links.
- **Mobile/60-FPS-friendly memory design**: Uses reusable stamped arrays (`gScore`, `cameFrom`, `openStamp`, `closedStamp`) and a pre-allocated binary heap to **eliminate per-repath garbage collection (GC) allocations**.
- **`TagBotAI.cs` & `BotSteering.cs`**: Smooth waypoint steering, stuck detection with immediate A\* repathing, deterministic RNG seeding option, and F1 debug path visualizer support.

### 4. Online Multiplayer & Host-Authoritative Lobbies
- **`NetworkMatchManager.cs` & `NetworkPlayerSync.cs`**: End-to-end online matchmaking via **Unity Services Authentication**, **Unity Relay** (join-code lobbies), and **Unity Netcode for GameObjects (NGO)** with server-authoritative connection approval and room configuration sync.

### 5. Procedural UI Design System, Audio & Accessibility
- **`GameManager.cs`**: Complete match state machine (`Home → Countdown → Playing → Round End`) handling timers, survival points/sec, catch bonuses, coin tracking, freezes/rescues, and mode configs.
- **Procedural Assets**: In-engine 9-slice UI panels and 17 cached vector icons (`UISpriteFactory.cs`, `UIKit.cs`), procedural arena textures (`TagGameBuilder.cs`), and synthesized SFX clips via `AudioClip.Create` (`TagAudio.cs`).
- **4 Cyber-Neon Arenas (`ArenaVisualDirector.cs`)**: *Neon Arena*, *Cargo Warehouse*, *Cyber Atrium*, and *Mega Compound* using GPU-instanced shared materials.
- **Accessibility & Performance**: Deuteranopia, Protanopia, and Tritanopia colorblind team palettes, `ReduceMotion` toggle, customizable `KeyBindings.cs`, and **< 0.9 ms/frame** combined UI/visual/audio overhead (60 FPS budget).

---

## Project Structure

```text
Assets/
├── Scripts/
│   ├── FirstPersonController.cs   # Player movement, stamina, vaulting, URP camera FX
│   ├── GameManager.cs             # Match state machine, scoring, rounds, game modes
│   ├── PickupItem.cs              # Respawning coins & speed-surge/ability pickups
│   ├── FloorTrap.cs               # Trigger-based slow hazard
│   ├── JumpPad.cs                 # Vertical launch pad (player + AI bots)
│   ├── HidingPod.cs               # Interactive arena hiding mechanics
│   ├── MapManager.cs              # Multi-arena loading & configuration
│   ├── NetworkMatchManager.cs     # Unity Netcode (NGO) + Relay lobbies & join codes
│   ├── NetworkPlayerSync.cs       # Remote avatar & state synchronization
│   ├── TagBotAI.cs                # Bot AI controller, chase/evade & stuck recovery
│   ├── TagAudio.cs                # Procedural SFX synthesizer
│   ├── AI/
│   │   ├── ArenaNavGrid.cs        # Zero-GC multi-layer 3D A* navigation graph
│   │   └── BotSteering.cs         # Smooth steering & velocity control
│   ├── UI/                        # Modular HUD, MenuFlowUI, UIKit, UISpriteFactory, UITheme
│   └── Visuals/                   # ArenaVisualDirector, GameFeelDirector, TrackerPulseVisual
├── Scenes/
│   └── TagArena.unity             # Main game scene
├── Materials/                     # URP arena, role, pickup, and hazard materials
├── Prefabs/                       # Reusable gameplay prefabs
└── Plugins/WebGL/                 # Clipboard & Poki bridge utilities
```

---

## Getting Started

1. Open the repository in **Unity Hub** using **Unity `6000.6.10f1`** (Unity 6, URP).
2. Open `Assets/Scenes/TagArena.unity`.
3. Press **Play** to test solo against A\* bots, or configure Unity Gaming Services (Relay + Authentication) in **Project Settings → Services** to host/join online Relay rooms.

See [VISUAL_STYLE_GUIDE.md](VISUAL_STYLE_GUIDE.md) for the cyber-neon UI/palette specification and [CREDITS.md](CREDITS.md) for asset attribution.
