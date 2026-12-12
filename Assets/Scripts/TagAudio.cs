using UnityEngine;

namespace TagGame
{
    [RequireComponent(typeof(AudioSource))]
    public class TagAudio : MonoBehaviour
    {
        public static TagAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioClip coinClip, abilityClip, trapClip, catchClip, tickClip, goClip, jumpPadClip, vaultClip, heartbeatClip;
        private float heartbeatTimer;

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

            coinClip = MakeTone(880f, 1320f, 0.14f, 0.28f);
            abilityClip = MakeTone(440f, 880f, 0.22f, 0.30f);
            trapClip = MakeTone(260f, 110f, 0.25f, 0.35f);
            catchClip = MakeTone(520f, 180f, 0.32f, 0.40f);
            tickClip = MakeTone(600f, 600f, 0.08f, 0.25f);
            goClip = MakeTone(780f, 1040f, 0.26f, 0.35f);
            jumpPadClip = MakeTone(300f, 920f, 0.20f, 0.30f);
            vaultClip = MakeTone(220f, 480f, 0.14f, 0.24f);
            heartbeatClip = MakeTone(95f, 55f, 0.12f, 0.32f);
        }

        public void PlayCoin() { Play(coinClip); }
        public void PlayCoinCombo(int comboCount)
        {
            if (coinClip == null || sfxSource == null) return;
            float prevPitch = sfxSource.pitch;
            sfxSource.pitch = Mathf.Clamp(1f + (comboCount - 1) * 0.065f, 1f, 1.48f);
            sfxSource.PlayOneShot(coinClip);
            sfxSource.pitch = prevPitch;
        }
        public void PlayAbility() { Play(abilityClip); }
        public void PlayTrap() { Play(trapClip); }
        public void PlayCatch() { Play(catchClip); }
        public void PlayTick() { Play(tickClip); }
        public void PlayGo() { Play(goClip); }
        public void PlayJumpPad() { Play(jumpPadClip); }
        public void PlayVault() { Play(vaultClip); }

        public void UpdateHeartbeat(bool active, float proximity)
        {
            if (!active) { heartbeatTimer = 0f; return; }
            heartbeatTimer -= Time.deltaTime;
            if (heartbeatTimer <= 0f)
            {
                sfxSource.PlayOneShot(heartbeatClip, Mathf.Lerp(0.25f, 0.75f, proximity));
                heartbeatTimer = Mathf.Lerp(0.85f, 0.32f, proximity);
            }
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
        }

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
                data[i] = Mathf.Sin(phase) * (1f - t) * volume;
            }

            AudioClip clip = AudioClip.Create("SFX", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
