using System.Collections;
using UnityEngine;
using ProjectRimba.Enemy;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Final cliff ambush lock-in encounter guarding Goal_Zone until all ambush loggers are defeated.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SummitAmbushArena : MonoBehaviour
    {
        [SerializeField] private AxeLumberjack[] ambushEnemies;
        [SerializeField] private AxeLumberjack[] wave2Enemies;
        [SerializeField] private GameObject entryBarricade;
        [SerializeField] private GameObject exitGate;
        [SerializeField] private float triggerX = 246.5f;

        private static SummitAmbushArena _activeInstance;
        private bool _locked;
        private bool _wave2Spawned;
        private bool _cleared;
        private Coroutine _bannerRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeInstance = null;
        }

        private void Awake()
        {
            _activeInstance = this;
            if (entryBarricade != null) entryBarricade.SetActive(false);
            if (exitGate != null) exitGate.SetActive(true);

            SubscribeEnemies(ambushEnemies, activeOnStart: true);
            SubscribeEnemies(wave2Enemies, activeOnStart: false);
        }

        private void OnDestroy()
        {
            if (_activeInstance == this) _activeInstance = null;
            UnsubscribeEnemies(ambushEnemies);
            UnsubscribeEnemies(wave2Enemies);
        }

        public static void ResetEntryBarricadeIfNotCleared()
        {
            if (_activeInstance == null || _activeInstance._cleared) return;
            _activeInstance._locked = false;
            if (_activeInstance.entryBarricade != null) _activeInstance.entryBarricade.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_locked || _cleared || !other.TryGetComponent(out OrangutanController _)) return;
            if (other.transform.position.x < triggerX - 0.5f && transform.position.x > other.transform.position.x + 2.5f) return;

            _locked = true;
            if (entryBarricade != null)
            {
                entryBarricade.SetActive(true);
                GameJuice.Burst(entryBarricade.transform.position, new Color(0.62f, 0.40f, 0.22f, 1f), 10, 4.5f, 0.16f);
            }
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.22f, 0.14f);
            }
            GameJuice.Play(SfxId.EnvGateSlam, 0.85f, 0.02f);
            ShowBanner("SERGAPAN PUNCAK!", "Kalahkan penebang! Pakai Gelondongan [Shift] atau Katrol di atas!", 2.6f);
        }

        private void HandleEnemyDefeated()
        {
            if (_cleared || !AreAllDefeated(ambushEnemies)) return;

            if (!_wave2Spawned && wave2Enemies != null && wave2Enemies.Length > 0)
            {
                _wave2Spawned = true;
                SpawnWave2();
                return;
            }

            if (!AreAllDefeated(wave2Enemies)) return;

            _cleared = true;
            if (entryBarricade != null)
            {
                GameJuice.Burst(entryBarricade.transform.position, new Color(0.68f, 0.44f, 0.24f, 1f), 12, 5.5f, 0.16f);
                entryBarricade.SetActive(false);
            }
            if (exitGate != null)
            {
                GameJuice.Burst(exitGate.transform.position, new Color(0.68f, 0.44f, 0.24f, 1f), 14, 6f, 0.18f);
                exitGate.SetActive(false);
            }
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.25f, 0.16f);
            }
            GameJuice.Play(SfxId.UiStageClear, 0.85f, 0.0f);
            ShowBanner("PUNCAK AMAN!", "Lanjut ke kanan menuju Garis Finis!", 2.6f);
        }

        private void SpawnWave2()
        {
            foreach (var enemy in wave2Enemies)
            {
                if (enemy == null || enemy.IsDefeated) continue;
                enemy.gameObject.SetActive(true);
                GameJuice.Burst(enemy.transform.position + Vector3.up * 1.1f, new Color(0.85f, 0.45f, 0.22f, 1f), 12, 5.0f, 0.16f);
            }

            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.24f, 0.15f);
            }
            GameJuice.Play(SfxId.EnvGateSlam, 0.85f, 0.02f);
            ShowBanner("GELOMBANG 2!", "Ayun dari cabang atas untuk Momentum Strike!", 2.4f);
        }

        private void SubscribeEnemies(AxeLumberjack[] group, bool activeOnStart)
        {
            if (group == null) return;
            foreach (var enemy in group)
            {
                if (enemy == null) continue;
                enemy.gameObject.SetActive(activeOnStart);
                enemy.OnDefeated += HandleEnemyDefeated;
            }
        }

        private void UnsubscribeEnemies(AxeLumberjack[] group)
        {
            if (group == null) return;
            foreach (var enemy in group)
            {
                if (enemy != null) enemy.OnDefeated -= HandleEnemyDefeated;
            }
        }

        private static bool AreAllDefeated(AxeLumberjack[] group)
        {
            if (group == null || group.Length == 0) return true;
            foreach (var enemy in group)
            {
                if (enemy != null && !enemy.IsDefeated) return false;
            }
            return true;
        }

        private void ShowBanner(string badge, string body, float duration)
        {
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(ShowBannerRoutine(badge, body, duration));
        }

        private IEnumerator ShowBannerRoutine(string badge, string body, float duration)
        {
            TutorialZone.SetOverrideBanner(badge, body);
            yield return new WaitForSecondsRealtime(duration);
            TutorialZone.ClearOverrideBanner();
            _bannerRoutine = null;
        }
    }
}
