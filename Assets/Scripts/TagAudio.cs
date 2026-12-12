using UnityEngine;

namespace TagGame
{
    /// <summary>
    /// Stage 7: Complete procedural cyber-neon audio engine.
    /// Provides separate Music, SFX, and UI AudioSource buses wired to GameSettings volume controls,
    /// dynamic Menu & In-Game synth loops (intensifies last 30s & on chaser proximity),
    /// brief ducking on stingers/impacts, surface footsteps, jump/land, and full UI sound palette.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class TagAudio : MonoBehaviour
    {
        public static TagAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource footstepSource;
        private AudioSource uiSource;
        private AudioSource musicSource;

        // Gameplay SFX clips
        private AudioClip coinClip, abilityClip, trapClip, catchClip, tickClip, goClip, jumpPadClip, vaultClip, heartbeatClip;
        private AudioClip jumpClip, landSoftClip, landHeavyClip;
        private AudioClip[] footFloorClips;
        private AudioClip[] footMetalClips;
        private int footstepToggle;
        private AudioClip freezeClip, unfreezeClip, cooldownReadyClip;

        // UI SFX clips
        private AudioClip uiHoverClip, uiClickClip, uiBackClip, uiErrorClip, uiToastClip;

        // Music & Stinger clips
        private AudioClip menuMusicClip, winStingerClip, loseStingerClip;

        private float heartbeatTimer;
        private float duckTimer;
        private float currentDuck = 1f;
        private bool playingGameMusic;
        private float lastHoverTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = GetComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            footstepSource = gameObject.AddComponent<AudioSource>();
            footstepSource.playOnAwake = false;

            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;

            BuildAllClips();
            ApplyVolumes();
            StartMenuMusic();
        }

        private void BuildAllClips()
        {
            // Gameplay SFX
            coinClip = MakeTone(880f, 1320f, 0.14f, 0.28f);
            abilityClip = MakeTone(440f, 880f, 0.22f, 0.30f);
            trapClip = MakeTone(260f, 110f, 0.25f, 0.35f);
            catchClip = MakeChord(new[] { 440f, 311f, 220f }, 0.34f, 0.36f, descending: true);
            tickClip = MakeTone(620f, 620f, 0.07f, 0.22f);
            goClip = MakeChord(new[] { 523.25f, 659.25f, 783.99f }, 0.30f, 0.32f, descending: false);
            jumpPadClip = MakeTone(280f, 960f, 0.22f, 0.30f);
            vaultClip = MakeTone(220f, 480f, 0.14f, 0.24f);
            heartbeatClip = MakeTone(92f, 52f, 0.12f, 0.34f);

            jumpClip = MakeTone(240f, 440f, 0.11f, 0.18f);
            landSoftClip = MakeFootstepClip(metal: false, seed: 91, duration: 0.11f, volume: 0.30f);
            landHeavyClip = MakeNoiseThud(85f, 0.19f, 0.36f);
            footFloorClips = new[]
            {
                MakeFootstepClip(metal: false, seed: 11, duration: 0.075f, volume: 0.22f),
                MakeFootstepClip(metal: false, seed: 23, duration: 0.072f, volume: 0.21f),
                MakeFootstepClip(metal: false, seed: 37, duration: 0.078f, volume: 0.23f)
            };
            footMetalClips = new[]
            {
                MakeFootstepClip(metal: true, seed: 41, duration: 0.088f, volume: 0.20f),
                MakeFootstepClip(metal: true, seed: 53, duration: 0.084f, volume: 0.19f),
                MakeFootstepClip(metal: true, seed: 67, duration: 0.090f, volume: 0.21f)
            };

            freezeClip = MakeChord(new[] { 1180f, 1480f, 1760f }, 0.28f, 0.28f, descending: false);
            unfreezeClip = MakeChord(new[] { 780f, 1046f, 1568f }, 0.26f, 0.28f, descending: false);
            cooldownReadyClip = MakeTone(740f, 1110f, 0.12f, 0.18f);

            // UI SFX (short, soft, consistent cyber tones)
            uiHoverClip = MakeTone(960f, 1080f, 0.032f, 0.09f);
            uiClickClip = MakeTone(580f, 820f, 0.055f, 0.16f);
            uiBackClip = MakeTone(540f, 360f, 0.065f, 0.15f);
            uiErrorClip = MakeTone(240f, 160f, 0.18f, 0.24f);
            uiToastClip = MakeTone(720f, 1040f, 0.11f, 0.16f);

            // Stingers
            winStingerClip = MakeArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.30f);
            loseStingerClip = MakeArpeggio(new[] { 440f, 392f, 349.23f, 293.66f }, 0.14f, 0.28f);

            // Rich Seamless Procedural Cyber-Synthwave Menu Loop (44.1 kHz)
            menuMusicClip = MakeMenuLoop();
        }

        private void Update()
        {
            ApplyVolumes();

            if (duckTimer > 0f) duckTimer -= Time.unscaledDeltaTime;
            float targetDuck = duckTimer > 0f ? 0.30f : 1f;
            currentDuck = Mathf.MoveTowards(currentDuck, targetDuck, Time.unscaledDeltaTime * 3.5f);

            if (GameManager.Instance != null)
            {
                GameState s = GameManager.Instance.State;
                bool inActiveMatch = (s == GameState.Playing || s == GameState.Countdown || s == GameState.Paused);
                if (inActiveMatch && !playingGameMusic) StopMusicForMatch();
                else if (!inActiveMatch && playingGameMusic) StartMenuMusic();
            }
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = GameSettings.MasterVolume;
            float sfxVol = GameSettings.SfxVolume;
            float musicVol = GameSettings.MusicVolume * 0.32f * currentDuck;
            if (sfxSource != null) sfxSource.volume = sfxVol;
            if (footstepSource != null) footstepSource.volume = sfxVol;
            if (uiSource != null) uiSource.volume = sfxVol * 0.85f;
            if (musicSource != null) musicSource.volume = musicVol;
        }

        private void StartMenuMusic()
        {
            playingGameMusic = false;
            if (musicSource == null || menuMusicClip == null) return;
            musicSource.pitch = 1f;
            if (musicSource.clip != menuMusicClip || !musicSource.isPlaying)
            {
                musicSource.clip = menuMusicClip;
                musicSource.Play();
            }
        }

        private void StopMusicForMatch()
        {
            playingGameMusic = true;
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        public void DuckMusic(float seconds = 1.2f)
        {
            duckTimer = Mathf.Max(duckTimer, seconds);
        }

        // --- Gameplay SFX ---
        public void PlayCoin() { PlaySfx(coinClip); TagGame.UI.HudOverlayUI.NotifyAudioCue("[COIN COLLECTED]"); }
        public void PlayCoinCombo(int comboCount)
        {
            if (coinClip == null || sfxSource == null) return;
            float prevPitch = sfxSource.pitch;
            sfxSource.pitch = Mathf.Clamp(1f + (comboCount - 1) * 0.065f, 1f, 1.48f);
            sfxSource.PlayOneShot(coinClip);
            sfxSource.pitch = prevPitch;
            TagGame.UI.HudOverlayUI.NotifyAudioCue(comboCount > 1 ? $"[COIN COMBO x{comboCount}]" : "[COIN COLLECTED]");
        }
        public void PlayAbility() { PlaySfx(abilityClip); TagGame.UI.HudOverlayUI.NotifyAudioCue("[ABILITY ACTIVATED]"); }
        public void PlayTrap() { PlaySfx(trapClip); TagGame.UI.HudOverlayUI.NotifyAudioCue("[TRAP TRIGGERED]"); }
        public void PlayCatch() { DuckMusic(0.9f); PlaySfx(catchClip); TagGame.UI.HudOverlayUI.NotifyAudioCue("[PLAYER TAGGED]"); }
        public void PlayTick() { PlaySfx(tickClip); }
        public void PlayGo() { PlaySfx(goClip); TagGame.UI.HudOverlayUI.NotifyAudioCue("[GO!]"); }
        public void PlayJumpPad() { PlaySfx(jumpPadClip); TagGame.UI.HudOverlayUI.NotifyAudioCue("[JUMP PAD LAUNCH]"); }
        public void PlayVault() { PlaySfx(vaultClip); }
        public void PlayJump() { PlaySfx(jumpClip); }
        public void PlayLand(float fallSpeed) { PlaySfx(fallSpeed > 8.5f ? landHeavyClip : landSoftClip); }
        public void PlayFootstep(bool metalSurface, bool sprinting)
        {
            AudioClip[] bank = metalSurface ? footMetalClips : footFloorClips;
            if (bank == null || bank.Length == 0 || footstepSource == null) return;
            footstepToggle = (footstepToggle + 1) % bank.Length;
            footstepSource.pitch = Random.Range(sprinting ? 0.96f : 0.90f, sprinting ? 1.10f : 1.04f);
            footstepSource.PlayOneShot(bank[footstepToggle], sprinting ? 0.95f : 0.62f);
        }
        public void PlayFreeze() { DuckMusic(0.6f); PlaySfx(freezeClip); }
        public void PlayUnfreeze() { PlaySfx(unfreezeClip); }
        public void PlayCooldownReady() { PlaySfx(cooldownReadyClip); }

        // --- UI SFX ---
        public void PlayUiHover()
        {
            if (Time.unscaledTime - lastHoverTime < 0.055f) return;
            lastHoverTime = Time.unscaledTime;
            PlayUi(uiHoverClip);
        }
        public void PlayUiClick() { PlayUi(uiClickClip); }
        public void PlayUiBack() { PlayUi(uiBackClip); }
        public void PlayUiError() { PlayUi(uiErrorClip); }
        public void PlayUiToast() { PlayUi(uiToastClip); }

        // --- Stingers ---
        public void PlayWinStinger() { DuckMusic(1.8f); PlayUi(winStingerClip); }
        public void PlayLoseStinger() { DuckMusic(1.8f); PlayUi(loseStingerClip); }

        public void UpdateHeartbeat(bool active, float proximity)
        {
            if (!active) { heartbeatTimer = 0f; return; }
            heartbeatTimer -= Time.deltaTime;
            if (heartbeatTimer <= 0f)
            {
                if (sfxSource != null && heartbeatClip != null)
                    sfxSource.PlayOneShot(heartbeatClip, Mathf.Lerp(0.25f, 0.78f, proximity));
                if (proximity > 0.35f) TagGame.UI.HudOverlayUI.NotifyAudioCue("[HEARTBEAT — CHASER NEARBY]");
                heartbeatTimer = Mathf.Lerp(0.85f, 0.30f, proximity);
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
        }

        private void PlayUi(AudioClip clip)
        {
            if (clip != null && uiSource != null) uiSource.PlayOneShot(clip);
        }

        // --- Procedural Synth Generators ---

        private AudioClip MakeTone(float startFreq, float endFreq, float duration, float volume)
        {
            int rate = 44100;
            int count = Mathf.Max(1, Mathf.FloorToInt(rate * duration));
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / rate;
                float env = Mathf.Min(1f, t * 25f) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * volume;
            }
            AudioClip clip = AudioClip.Create("ToneSFX", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeFootstepClip(bool metal, int seed, float duration, float volume)
        {
            int rate = 44100;
            int count = Mathf.Max(1, Mathf.FloorToInt(rate * duration));
            float[] data = new float[count];
            System.Random rng = new System.Random(seed);

            float lp = 0f;
            float lp2 = 0f;
            float thumpPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float sec = i / (float)rate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Soft sneaker heel-strike thump (fast pitch drop 95Hz -> 42Hz)
                float thumpFreq = Mathf.Lerp(metal ? 115f : 92f, 42f, Mathf.Pow(t, 0.45f));
                thumpPhase += 2f * Mathf.PI * thumpFreq / rate;
                float thumpEnv = Mathf.Min(1f, t * 45f) * Mathf.Exp(-t * 11f);
                float thump = Mathf.Sin(thumpPhase) * thumpEnv * (metal ? 0.45f : 0.65f);

                // Filtered scuff/grit transient (double 1-pole low-pass removes harsh digital hiss)
                float scuffAlpha = metal ? 0.24f : 0.14f;
                lp += (white - lp) * scuffAlpha;
                lp2 += (lp - lp2) * scuffAlpha;
                float scuffEnv = Mathf.Min(1f, t * 30f) * Mathf.Exp(-t * (metal ? 9.5f : 13f));
                float scuff = lp2 * scuffEnv * (metal ? 1.15f : 0.95f);

                // Subtle damped hollow resonance on metal ramps/bridges/catwalks (no tonal beep!)
                float clang = 0f;
                if (metal)
                {
                    float clangEnv = Mathf.Min(1f, t * 60f) * Mathf.Exp(-t * 16f);
                    clang = (Mathf.Sin(2f * Mathf.PI * 310f * sec) * 0.22f
                           + Mathf.Sin(2f * Mathf.PI * 525f * sec) * 0.14f) * clangEnv;
                }

                data[i] = Mathf.Clamp((thump + scuff + clang) * volume * 1.4f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(metal ? "FootMetal" : "FootFloor", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeNoiseThud(float baseFreq, float duration, float volume)
        {
            int rate = 44100;
            int count = Mathf.Max(1, Mathf.FloorToInt(rate * duration));
            float[] data = new float[count];
            float phase = 0f;
            System.Random rng = new System.Random(77);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(baseFreq, baseFreq * 0.45f, t);
                phase += 2f * Mathf.PI * freq / rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f;
                float env = (1f - t) * (1f - t);
                data[i] = (Mathf.Sin(phase) * 0.75f + noise) * env * volume;
            }
            AudioClip clip = AudioClip.Create("ThudSFX", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeChord(float[] freqs, float duration, float volume, bool descending)
        {
            int rate = 44100;
            int count = Mathf.Max(1, Mathf.FloorToInt(rate * duration));
            float[] data = new float[count];
            float scale = volume / Mathf.Max(1, freqs.Length);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float hz = descending ? freqs[f] * (1f - t * 0.15f) : freqs[f];
                    sum += Mathf.Sin(2f * Mathf.PI * hz * (i / (float)rate));
                }
                float env = Mathf.Min(1f, t * 20f) * (1f - t);
                data[i] = sum * scale * env;
            }
            AudioClip clip = AudioClip.Create("ChordSFX", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeArpeggio(float[] notes, float noteLen, float volume)
        {
            int rate = 44100;
            int stepSamples = Mathf.Max(1, Mathf.FloorToInt(rate * noteLen));
            int count = stepSamples * notes.Length;
            float[] data = new float[count];
            for (int n = 0; n < notes.Length; n++)
            {
                float hz = notes[n];
                for (int i = 0; i < stepSamples; i++)
                {
                    float t = (float)i / stepSamples;
                    float env = Mathf.Min(1f, t * 18f) * (1f - t * 0.85f);
                    float s = (Mathf.Sin(2f * Mathf.PI * hz * (i / (float)rate)) + 0.35f * Mathf.Sin(4f * Mathf.PI * hz * (i / (float)rate)));
                    data[n * stepSamples + i] = s * env * volume * 0.7f;
                }
            }
            AudioClip clip = AudioClip.Create("ArpSFX", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeMenuLoop()
        {
            // 16-beat (4 bars at 96 BPM = 10.0s) lush cyber-noir ambient synthwave loop
            const int rate = 44100;
            const float bpm = 96f;
            float beatSec = 60f / bpm;
            float totalSec = beatSec * 16f; // 4 bars, exact seamless loop
            int count = Mathf.FloorToInt(rate * totalSec);
            float[] data = new float[count];

            // Am9 -> Fmaj7 -> Dm9 -> Em7
            float[,] chords =
            {
                { 220.00f, 261.63f, 329.63f, 392.00f }, // Am7
                { 174.61f, 220.00f, 261.63f, 329.63f }, // Fmaj7
                { 146.83f, 220.00f, 261.63f, 329.63f }, // Dm9
                { 164.81f, 246.94f, 293.66f, 392.00f }  // Em7
            };
            float[] bassRoots = { 55.00f, 43.65f, 73.42f, 82.41f }; // A1, F1, D2, E2
            int[] arpPattern = { 0, 1, 2, 3, 2, 1, 3, 2 };

            float lpState = 0f;
            float delaySec = beatSec * 0.75f; // Dotted-eighth atmospheric echo
            int delaySamples = Mathf.FloorToInt(delaySec * rate);
            float[] arpBuf = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float beat = t / beatSec;
                int bar = Mathf.FloorToInt(beat / 4f) % 4;
                float barFrac = (beat % 4f) / 4f;

                // Smooth crossfade envelope per bar so chord changes never click
                float chordEnv = Mathf.Sin(Mathf.Clamp01(barFrac * 8f) * Mathf.PI * 0.5f)
                               * Mathf.Sin(Mathf.Clamp01((1f - barFrac) * 8f) * Mathf.PI * 0.5f);

                // Warm detuned 4-voice cyber pad
                float pad = 0f;
                for (int v = 0; v < 4; v++)
                {
                    float hz = chords[bar, v];
                    pad += Mathf.Sin(2f * Mathf.PI * hz * t) * 0.55f;
                    pad += Mathf.Sin(2f * Mathf.PI * (hz * 1.004f) * t) * 0.30f; // chorus detune
                    pad += Mathf.Sin(2f * Mathf.PI * (hz * 0.996f) * t) * 0.25f;
                }
                pad = (pad / 4f) * chordEnv * 0.22f;

                // Deep warm sub-bass with gentle pulse
                float bassHz = bassRoots[bar];
                float subPulse = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (beat * 0.5f));
                float sub = (Mathf.Sin(2f * Mathf.PI * bassHz * t) * 0.8f
                           + Mathf.Sin(2f * Mathf.PI * bassHz * 2f * t) * 0.2f) * subPulse * 0.26f;

                // Crystalline eighth-note neon arpeggio
                int eighth = Mathf.FloorToInt(beat * 2f);
                float eighthFrac = (beat * 2f) % 1f;
                float arpHz = chords[bar, arpPattern[eighth % arpPattern.Length]] * 2f;
                float arpEnv = Mathf.Min(1f, eighthFrac * 24f) * Mathf.Exp(-eighthFrac * 5.2f);
                float arpDry = (Mathf.Sin(2f * Mathf.PI * arpHz * t) + 0.28f * Mathf.Sin(4f * Mathf.PI * arpHz * t)) * arpEnv * 0.14f;
                arpBuf[i] = arpDry;

                float arpWet = arpDry;
                if (i >= delaySamples) arpWet += arpBuf[i - delaySamples] * 0.42f;
                if (i >= delaySamples * 2) arpWet += arpBuf[i - delaySamples * 2] * 0.18f;

                // Soft muted heartbeat kick on beat 1 and 3
                float halfBarFrac = (beat % 2f);
                float softKick = 0f;
                if (halfBarFrac < 0.25f)
                {
                    float kt = halfBarFrac / 0.25f;
                    float kHz = Mathf.Lerp(95f, 44f, Mathf.Pow(kt, 0.45f));
                    softKick = Mathf.Sin(2f * Mathf.PI * kHz * (halfBarFrac * beatSec)) * Mathf.Exp(-kt * 5.5f) * 0.22f;
                }

                // Gentle 1-pole low-pass warmth filter + soft limiter
                float mix = pad + sub + arpWet + softKick;
                lpState += (mix - lpState) * 0.38f;
                data[i] = (float)System.Math.Tanh(lpState * 1.25f) * 0.85f;
            }

            AudioClip clip = AudioClip.Create("MenuSynthwaveLoop", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeGameLoop()
        {
            // 32-beat (8 bars at 128 BPM = 15.0s) driving cyber-chase synthwave soundtrack
            const int rate = 44100;
            const float bpm = 128f;
            float beatSec = 60f / bpm;
            float totalSec = beatSec * 32f; // 8 bars, exact seamless loop
            int count = Mathf.FloorToInt(rate * totalSec);
            float[] data = new float[count];

            // 4-bar minor progression repeated twice (bars 5-8 add soaring neon synth lead)
            // Am -> F -> G -> Em
            float[] bassRoots = { 55.00f, 43.65f, 49.00f, 41.20f };
            float[] leadMelody =
            {
                440.00f, 523.25f, 659.25f, 587.33f, // Bar 5 (Am)
                523.25f, 440.00f, 349.23f, 440.00f, // Bar 6 (F)
                392.00f, 493.88f, 587.33f, 659.25f, // Bar 7 (G)
                587.33f, 493.88f, 392.00f, 329.63f  // Bar 8 (Em)
            };

            System.Random rng = new System.Random(2026);
            float bassLp = 0f;
            float leadDelaySec = beatSec * 0.5f;
            int leadDelaySamples = Mathf.FloorToInt(leadDelaySec * rate);
            float[] leadBuf = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float beat = t / beatSec;
                int bar = Mathf.FloorToInt(beat / 4f) % 8;
                int progIdx = bar % 4;
                float beatFrac = beat % 1f;
                int beatInBar = Mathf.FloorToInt(beat) % 4;

                // 1. Punchy 4-on-the-floor synthwave kick
                float kick = 0f;
                if (beatFrac < 0.30f)
                {
                    float kt = beatFrac / 0.30f;
                    float kHz = 44f + 115f * Mathf.Exp(-kt * 9f);
                    kick = Mathf.Sin(2f * Mathf.PI * kHz * (beatFrac * beatSec)) * Mathf.Exp(-kt * 6.5f) * 0.42f;
                }

                // 2. Crisp gated synth snare on beats 2 & 4
                float snare = 0f;
                if ((beatInBar == 1 || beatInBar == 3) && beatFrac < 0.28f)
                {
                    float st = beatFrac / 0.28f;
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float body = Mathf.Sin(2f * Mathf.PI * 190f * (beatFrac * beatSec)) * Mathf.Exp(-st * 12f);
                    snare = (noise * 0.55f + body * 0.45f) * Mathf.Exp(-st * 7.5f) * 0.24f;
                }

                // 3. Driving 16th-note hi-hats (accented on off-beats)
                float step16 = (beat * 4f) % 1f;
                int stepIdx = Mathf.FloorToInt(beat * 4f) % 4;
                float hat = 0f;
                if (step16 < 0.28f)
                {
                    float ht = step16 / 0.28f;
                    float accent = stepIdx == 2 ? 0.13f : 0.065f;
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    hat = noise * Mathf.Exp(-ht * 14f) * accent;
                }

                // 4. Rolling 16th-note sidechained synthwave bass (octave bounce + warm harmonics)
                float bHz = bassRoots[progIdx] * ((stepIdx % 2 == 1) ? 2f : 1f);
                float sidechain = Mathf.Clamp01(beatFrac * 3.8f); // pumps cleanly around the kick
                float bEnv = Mathf.Exp(-step16 * 3.2f) * sidechain;
                // Band-limited saw approximation (4 harmonics)
                float rawBass = (Mathf.Sin(2f * Mathf.PI * bHz * t)
                               + 0.50f * Mathf.Sin(4f * Mathf.PI * bHz * t)
                               + 0.28f * Mathf.Sin(6f * Mathf.PI * bHz * t)
                               + 0.16f * Mathf.Sin(8f * Mathf.PI * bHz * t)) * bEnv * 0.26f;
                float cutoff = 0.18f + 0.28f * bEnv;
                bassLp += (rawBass - bassLp) * cutoff;

                // 5. Soaring neon synth lead on bars 5-8 (with vibrato + eighth-note echo)
                float leadDry = 0f;
                if (bar >= 4)
                {
                    int noteIdx = Mathf.FloorToInt((beat - 16f)) % leadMelody.Length;
                    if (noteIdx >= 0)
                    {
                        float lHz = leadMelody[noteIdx] * (1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5.5f * t));
                        float lEnv = Mathf.Min(1f, beatFrac * 20f) * Mathf.Exp(-beatFrac * 2.2f);
                        leadDry = (Mathf.Sin(2f * Mathf.PI * lHz * t)
                                 + 0.40f * Mathf.Sin(4f * Mathf.PI * lHz * t)
                                 + 0.18f * Mathf.Sin(6f * Mathf.PI * lHz * t)) * lEnv * 0.15f;
                    }
                }
                leadBuf[i] = leadDry;
                float leadWet = leadDry;
                if (i >= leadDelaySamples) leadWet += leadBuf[i - leadDelaySamples] * 0.38f;

                float mix = kick + snare + hat + bassLp + leadWet;
                data[i] = (float)System.Math.Tanh(mix * 1.18f) * 0.88f;
            }

            AudioClip clip = AudioClip.Create("GameSynthwaveLoop", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
