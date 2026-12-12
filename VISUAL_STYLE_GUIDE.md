# Tag Arena — Visual Style Guide

This guide documents the cyber-neon Design System implemented across Tag Arena so future screens, HUD modules, and arenas stay visually cohesive.

## 1. Color Palette (`Assets/Resources/UITheme.asset`)

| Role | Hex | Usage |
| :--- | :--- | :--- |
| **Primary (Cyan)** | `#22E5FF` | Primary accents, active borders, focus states, timers |
| **Primary Dark (Teal)** | `#0E6E87` | Primary button fills, active tab backgrounds |
| **Runner** | `#2AB8FF` | Runner role badge, radar blips, character accents |
| **Chaser** | `#D91717` / `#FF4D3D` | Chaser threat color, target-lock reticle, danger vignette |
| **Tag Freeze Accent** | `#8B6BFF` | Tag Freeze mode cards, Global Sonar, online headers |
| **Success** | `#22D17A` | Play / Start / Ready / Win banners |
| **Warning** | `#FFB830` | Coins, New Record badges, Host Crown, last-30s timer |
| **Danger** | `#F03E4E` | Quit / Leave / Error messages / last-10s pulse |
| **Surface** | `#0B111E` (88% alpha) | Primary translucent cyber panels over 3D arena |
| **Surface Raised** | `#141E33` (94% alpha) | Nested cards, stat chips, inactive buttons |
| **Text Primary** | `#F2F7FF` | Primary labels (~16:1 contrast on Surface, WCAG AAA) |
| **Text Muted** | `#9EB3CC` | Captions & secondary copy (~7.8:1 contrast, WCAG AA+) |

> **Colorblind Overrides**: Always read team colors via `GameSettings.GetRunnerColor()` and `GameSettings.GetChaserColor()` so Deuteranopia, Protanopia, and Tritanopia palettes stay consistent everywhere.

## 2. Typography & Scale (`UITheme`)
- **Fonts**: Assign any OFL sci-fi display font (e.g. *Orbitron*, *Rajdhani*) to `UITheme.displayFont` and a clean body font (e.g. *Exo 2*, *Inter*) to `UITheme.bodyFont` via `Tools → Tag Arena → Build TMP Fonts From Assets-Fonts`.
- **Scale**: `Title` 56 · `Heading` 34 · `Subheading` 22 · `Body` 18 · `Caption` 14 · `HUD Number` 38.

## 3. Surfaces, Motion & Controls (`UIKit` & `UIComponents`)
- **Panels**: Always use `UIKit.CreatePanel(...)` (chamfered 9-slice corners, subtle inner glow border, soft drop shadow, optional top accent bar).
- **Buttons**: Always use `UIKit.CreateButton(...)` or attach `UIButtonMotion` (`hoverScale 1.035`, `pressScale 0.96`, `0.12 s` transition, automatic `PlayUiHover()`).
- **Screen Transitions**: Attach `MenuScreenAnimator` to every full-screen menu panel (`0.24 s` cubic ease-out fade+slide, auto-focuses first button for keyboard navigation, respects `GameSettings.ReduceMotion`).
- **Icons**: Use `UISpriteFactory.GetIcon(UIIconId)` (17 cached 64×64 vector icons).

## 4. 3D Arena Palettes (`ArenaVisualDirector`)
- **Neon Arena**: Cyan (`#24EBFF`) & Magenta (`#F542D6`) over cool slate walls (`#4D5C75`).
- **Cargo Warehouse**: Golden Sunset Orange (`#FF8F24`) & Teal (`#2EDBF5`).
- **Cyber Atrium**: Synthwave Purple (`#C252FF`) & Aqua (`#24F0E0`).
- **Mega Compound**: Arctic Cyan (`#38E0FF`) & Amber (`#FFB838`).

## 5. Performance Budget (60 FPS Mid-Range PC Target)
- UI sprites & icons: generated once and cached (`< 0.15 ms/frame` total UI update).
- Arena trims & distant skyline: GPU-instanced shared materials, zero extra colliders, `ShadowCastingMode.Off` (`~0.35 ms/frame`).
- Juice effects: single pooled `ParticleSystem` burst emitter (`maxParticles = 160`) + lightweight rings (`< 0.25 ms/frame`).
- Audio: procedural clips synthesized once at startup (`< 0.1 ms/frame`).
- **Combined Stage 1–9 frame overhead**: **< 0.9 ms/frame** (comfortably within the 16.6 ms / 60 FPS budget).
