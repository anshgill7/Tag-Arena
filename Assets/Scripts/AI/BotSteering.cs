using System;
using UnityEngine;

namespace TagGame.AI
{
    /// <summary>
    /// Smooth horizontal locomotion steering for AI bots:
    /// acceleration/deceleration, turn-rate limiting, and whisker-based wall/obstacle avoidance.
    /// </summary>
    [Serializable]
    public class BotSteering
    {
        [Header("Steering Tuning")]
        [SerializeField] private float acceleration = 22f;
        [SerializeField] private float deceleration = 26f;
        [SerializeField] private float maxTurnRateDegPerSec = 360f;
        [SerializeField] private float wallAvoidDistance = 1.65f;
        [SerializeField] private float wallAvoidWeight = 0.85f;
        [SerializeField] private float whiskerAngleDeg = 34f;

        private Vector3 currentVelocity;
        private Vector3 currentHeading = Vector3.forward;

        public Vector3 CurrentVelocity => currentVelocity;
        public Vector3 CurrentHeading => currentHeading;

        public void Reset(Vector3 forward)
        {
            currentVelocity = Vector3.zero;
            forward.y = 0f;
            currentHeading = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }

        public Vector3 ComputeHorizontalVelocity(
            Transform botTransform,
            Vector3 desiredDirection,
            float targetSpeed,
            bool enableWallAvoidance,
            float deltaTime)
        {
            Vector3 desired = desiredDirection;
            desired.y = 0f;

            if (desired.sqrMagnitude < 0.0001f || targetSpeed <= 0.01f)
            {
                currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, deceleration * deltaTime);
                return currentVelocity;
            }
            desired.Normalize();

            // Soft obstacle/wall avoidance using 3 forward whiskers at waist height
            if (enableWallAvoidance && wallAvoidDistance > 0.1f)
            {
                Vector3 avoid = ComputeWallAvoidance(botTransform.position, desired);
                if (avoid.sqrMagnitude > 0.0001f)
                {
                    desired = (desired + avoid * wallAvoidWeight).normalized;
                }
            }

            // Smooth turn-rate limiting so the bot never snaps instantaneously between waypoints
            float maxRad = maxTurnRateDegPerSec * Mathf.Deg2Rad * deltaTime;
            currentHeading = Vector3.RotateTowards(currentHeading, desired, maxRad, 0f);
            currentHeading.y = 0f;
            if (currentHeading.sqrMagnitude > 0.0001f) currentHeading.Normalize();
            else currentHeading = desired;

            // Slightly reduce speed on sharp turns for natural cornering
            float alignment = Mathf.Clamp01(Vector3.Dot(currentHeading, desired));
            float cornerSpeedFactor = Mathf.Lerp(0.65f, 1.0f, alignment);
            Vector3 targetVel = currentHeading * (targetSpeed * cornerSpeedFactor);

            float rate = targetVel.sqrMagnitude >= currentVelocity.sqrMagnitude ? acceleration : deceleration;
            currentVelocity = Vector3.MoveTowards(currentVelocity, targetVel, rate * deltaTime);
            return currentVelocity;
        }

        private Vector3 ComputeWallAvoidance(Vector3 footPos, Vector3 forwardDir)
        {
            Vector3 origin = footPos + Vector3.up * 0.9f;
            Vector3 totalAvoid = Vector3.zero;

            // Center whisker
            totalAvoid += CastWhisker(origin, forwardDir, wallAvoidDistance, 1.0f);
            // Left & right angled whiskers
            Vector3 leftDir = Quaternion.Euler(0f, -whiskerAngleDeg, 0f) * forwardDir;
            Vector3 rightDir = Quaternion.Euler(0f, whiskerAngleDeg, 0f) * forwardDir;
            totalAvoid += CastWhisker(origin, leftDir, wallAvoidDistance * 0.9f, 0.75f);
            totalAvoid += CastWhisker(origin, rightDir, wallAvoidDistance * 0.9f, 0.75f);

            totalAvoid.y = 0f;
            if (totalAvoid.sqrMagnitude > 1f) totalAvoid.Normalize();
            return totalAvoid;
        }

        private Vector3 CastWhisker(Vector3 origin, Vector3 dir, float dist, float weight)
        {
            if (!Physics.SphereCast(origin, 0.28f, dir, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
                return Vector3.zero;

            if (hit.collider.GetComponentInParent<TagParticipant>() != null) return Vector3.zero;
            // Ignore walkable slopes (ramps)
            if (hit.normal.y > 0.55f) return Vector3.zero;

            float strength = (1f - Mathf.Clamp01(hit.distance / dist)) * weight;
            Vector3 pushOut = new Vector3(hit.normal.x, 0f, hit.normal.z);
            if (pushOut.sqrMagnitude < 0.001f) return Vector3.zero;
            pushOut.Normalize();

            // Combine outward normal with wall-tangent slide so the bot glides cleanly past walls
            Vector3 tangent = Vector3.Cross(Vector3.up, pushOut);
            if (Vector3.Dot(tangent, dir) < 0f) tangent = -tangent;
            return (pushOut * 0.85f + tangent * 0.45f) * strength;
        }
    }
}
