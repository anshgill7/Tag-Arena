using TagGame.Visuals;
using UnityEngine;

namespace TagGame
{
    [RequireComponent(typeof(Collider))]
    public class JumpPad : MonoBehaviour
    {
        [SerializeField] private float launchVelocity = 13.5f;
        private float lastLaunchTime;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time - lastLaunchTime < 0.4f) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            FirstPersonController fps = other.GetComponent<FirstPersonController>();
            if (fps != null)
            {
                fps.Launch(launchVelocity);
                lastLaunchTime = Time.time;
                if (TagAudio.Instance != null) TagAudio.Instance.PlayJumpPad();
                GameFeelDirector.Instance.OnJumpPadLaunched(transform.position, isLocalPlayer: true);
                return;
            }

            TagBotAI bot = other.GetComponent<TagBotAI>();
            if (bot != null)
            {
                bot.Launch(launchVelocity);
                lastLaunchTime = Time.time;
                if (TagAudio.Instance != null) TagAudio.Instance.PlayJumpPad();
                GameFeelDirector.Instance.OnJumpPadLaunched(transform.position, isLocalPlayer: false);
            }
        }
    }
}
