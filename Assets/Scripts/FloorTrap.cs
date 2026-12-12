using UnityEngine;

namespace TagGame
{
    [RequireComponent(typeof(Collider))]
    public class FloorTrap : MonoBehaviour
    {
        [SerializeField] private float slowMultiplier = 0.25f;
        [SerializeField] private float slowDuration = 2.5f;

        private TagParticipant owner;
        private float age;
        private bool triggered;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        public void Initialize(TagParticipant chaserOwner)
        {
            owner = chaserOwner;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= 25f || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || age < 0.35f) return;

            TagParticipant target = other.GetComponentInParent<TagParticipant>();
            if (target == null || target == owner) return;
            if (target.CurrentRole != PlayerRole.Runner) return;

            triggered = true;
            target.ApplySlow(slowMultiplier, slowDuration);
            if (GameManager.Instance != null) GameManager.Instance.NotifyTrapTriggered(target);
            Destroy(gameObject);
        }
    }
}
