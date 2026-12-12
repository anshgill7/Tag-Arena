# Tag Arena — Asset Credits & Licenses

All assets listed below are legally shippable in commercial and non-commercial builds.

## In-Engine / Procedural Assets (Original, MIT / Project-Owned)
- **UI 9-Slice Panels, Borders, Shadows, Pills & Circles** (`Assets/Scripts/UI/UISpriteFactory.cs`) — generated procedurally in-engine.
- **UI Vector Icon Set** (Play, Settings, Help, Quit, Back, Map, Clock, Runner, Chaser, Coin, Snowflake, Sonar, Dash, Ready Check, Crown, Copy, Warning — `Assets/Scripts/UI/UISpriteFactory.cs`) — generated procedurally in-engine.
- **Arena Procedural Textures & Materials** (`FloorGridTex`, `WallPanelTex`, `CrateTex`) — generated in-engine by `TagGameBuilder.cs`.
- **Synthesized SFX Tones** (`Assets/Scripts/TagAudio.cs`) — generated in-engine via `AudioClip.Create`.

## Recommended Free OFL Fonts (Optional Drop-In)
To upgrade from the built-in TextMeshPro fallback font to custom cyber typography:
1. Download **Orbitron** (SIL Open Font License 1.1, Google Fonts) and **Exo 2** (SIL Open Font License 1.1, Google Fonts).
2. Place `Orbitron-Bold.ttf` and `Exo2-Regular.ttf` in `Assets/Fonts/`.
3. In Unity, click **`Tools → Tag Arena → Build TMP Fonts From Assets-Fonts`** to auto-generate SDF `TMP_FontAsset`s and bind them to `Assets/Resources/UITheme.asset`.
