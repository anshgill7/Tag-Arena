using UnityEngine;

namespace TagGame
{
    /// <summary>
    /// Smoothly orbits the live 3D arena while on the Home Screen, switching back to
    /// the First-Person Player Camera as soon as a match starts.
    /// </summary>
    public class MenuCameraOrbit : MonoBehaviour
    {
        [SerializeField] private Camera menuCamera;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float orbitSpeed = 7f;

        private float angle;
        private float currentRadius = 28f;
        private float currentHeight = 14f;

        private void Awake()
        {
            if (menuCamera == null) menuCamera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (GameManager.Instance == null || menuCamera == null) return;

            bool showMenuCam = (GameManager.Instance.State == GameState.Home);
            if (menuCamera.enabled != showMenuCam) menuCamera.enabled = showMenuCam;
            if (playerCamera != null && playerCamera.enabled == showMenuCam) playerCamera.enabled = !showMenuCam;

            if (!showMenuCam) return;

            float targetRadius = 28f;
            float targetHeight = 14f;
            if (MapManager.Instance != null)
            {
                ArenaMap m = MapManager.Instance.CurrentMap;
                if (m == ArenaMap.CargoWarehouse) { targetRadius = 38f; targetHeight = 17f; }
                else if (m == ArenaMap.CyberAtrium) { targetRadius = 42f; targetHeight = 19f; }
                else if (m == ArenaMap.MegaCompound) { targetRadius = 54f; targetHeight = 23f; }
            }

            currentRadius = Mathf.Lerp(currentRadius, targetRadius, 3f * Time.deltaTime);
            currentHeight = Mathf.Lerp(currentHeight, targetHeight, 3f * Time.deltaTime);
            float driftMult = GameSettings.ReduceMotion ? 0.25f : 1f;
            angle += orbitSpeed * driftMult * Time.deltaTime;
            float verticalDrift = GameSettings.ReduceMotion ? 0f : Mathf.Sin(Time.unscaledTime * 0.45f) * 1.4f;

            float rad = angle * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(rad) * currentRadius, currentHeight + verticalDrift, Mathf.Sin(rad) * currentRadius);
            transform.position = pos;
            transform.LookAt(new Vector3(0f, 2.2f, 0f));
        }
    }
}
