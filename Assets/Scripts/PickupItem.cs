using System.Collections.Generic;
using UnityEngine;

namespace TagGame
{
    public enum PickupKind
    {
        Coin,
        ChaserAbility
    }

    /// <summary>
    /// Handles both Runner Coins (points) and Chaser Special Abilities/Traps.
    /// Automatically respawns after a cooldown so the arena stays dynamic.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PickupItem : MonoBehaviour
    {
        private static readonly List<PickupItem> activeList = new List<PickupItem>();
        public static PickupItem[] ActivePickups => activeList.ToArray();

        [Header("Pickup Config")]
        [SerializeField] private PickupKind kind = PickupKind.Coin;
        [SerializeField] private AbilityType abilityType = AbilityType.SpeedSurge;
        [SerializeField] private int coinPoints = 100;
        [SerializeField] private float respawnDelay = 4.5f;

        [Header("Animation")]
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.16f;
        [SerializeField] private float bobFrequency = 2.4f;

        private Vector3 basePosition;
        private float respawnTimer;
        private bool isAvailable = true;
        private Renderer[] renderers;
        private Collider triggerCollider;

        public PickupKind Kind => kind;
        public AbilityType Ability => abilityType;
        public bool IsAvailable => isAvailable;

        private void Awake()
        {
            basePosition = transform.position;
            renderers = GetComponentsInChildren<Renderer>(true);
            triggerCollider = GetComponent<Collider>();
            triggerCollider.isTrigger = true;
        }

        private void OnEnable()
        {
            if (!activeList.Contains(this)) activeList.Add(this);
        }

        private void OnDisable()
        {
            activeList.Remove(this);
        }

        public void Configure(PickupKind pickupKind, AbilityType ability, int points = 100, float respawn = 4.5f)
        {
            kind = pickupKind;
            abilityType = ability;
            coinPoints = points;
            respawnDelay = respawn;
        }

        public void ResetPickup()
        {
            respawnTimer = 0f;
            SetAvailable(true);
        }

        private void Update()
        {
            if (!isAvailable)
            {
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
                {
                    respawnTimer -= Time.deltaTime;
                    if (respawnTimer <= 0f)
                    {
                        SetAvailable(true);
                    }
                }
                return;
            }

            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float yOffset = Mathf.Sin(Time.time * bobFrequency + basePosition.x) * bobAmplitude;
            transform.position = basePosition + Vector3.up * yOffset;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isAvailable) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            TagParticipant participant = other.GetComponentInParent<TagParticipant>();
            if (participant == null) return;

            if (kind == PickupKind.Coin)
            {
                if (participant.CurrentRole != PlayerRole.Runner) return;
                GameManager.Instance.OnCoinCollected(participant, coinPoints);
                Consume();
            }
            else if (kind == PickupKind.ChaserAbility)
            {
                if (participant.CurrentRole != PlayerRole.Chaser) return;
                if (participant.TryGrantAbility(abilityType))
                {
                    Consume();
                }
            }
        }

        private void Consume()
        {
            respawnTimer = respawnDelay;
            SetAvailable(false);
        }

        private void SetAvailable(bool available)
        {
            isAvailable = available;
            if (triggerCollider != null) triggerCollider.enabled = available;
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].enabled = available;
                }
            }
        }
    }
}
