using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ProjectRimba.Enemy;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// First-encounter spotlight camera zoom and first-attack slow-motion reaction tutorial per enemy type.
    /// </summary>
    [RequireComponent(typeof(AxeLumberjack))]
    public class EnemyIntroTutorial : MonoBehaviour
    {
        [SerializeField] private string enemyTypeId = "axe_lumberjack";
        [SerializeField] private Transform playerTransform;
        [SerializeField] private float introTriggerDistance = 12.5f;
        [SerializeField] private float introOrthoSize = 5.8f;
        [SerializeField] private float introDuration = 1.85f;
        [SerializeField] private float introSlowMoScale = 0.25f;
        [SerializeField] private float combatSlowMoScale = 0.22f;
        [SerializeField] private float combatSlowMoDuration = 1.9f;

        [Header("Tutorial Copy")]
        [SerializeField] private string introBadge = "MUSUH BARU  •  PENEBANG KAPAK";
        [SerializeField] private string introBody = "Menyerang jarak dekat & melempar kapak. Perhatikan garis bidik merahnya!";
        [SerializeField] private string throwSlowMoBadge = "AWAS LEMPARAN!  •  SPACE / SHIFT / KLIK KANAN";
        [SerializeField] private string throwSlowMoBody = "Garis merah terkunci sesaat sebelum lempar — Lompat, Charge [Shift], atau Grapple!";
        [SerializeField] private string meleeSlowMoBadge = "SERANGAN DEKAT!  •  KLIK KIRI / SHIFT";
        [SerializeField] private string meleeSlowMoBody = "Penebang mengayun kapak! Pukul untuk interupsi atau Charge [Shift] menjauh.";

        public static bool IsSlowMoActive { get; private set; }
        public static float ActiveSlowMoScale { get; private set; } = 1f;

        private static readonly HashSet<string> _seenIntros = new HashSet<string>();
        private static readonly HashSet<string> _seenCombatSlowMo = new HashSet<string>();

        private AxeLumberjack _logger;
        private CameraFollow2D _camFollow;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _losHits = new RaycastHit2D[4];
        private Coroutine _activeRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _seenIntros.Clear();
            _seenCombatSlowMo.Clear();
            IsSlowMoActive = false;
            ActiveSlowMoScale = 1f;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        private void Awake()
        {
            _logger = GetComponent<AxeLumberjack>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = groundLayer >= 0,
                layerMask = groundLayer >= 0 ? (1 << groundLayer) : 0,
                useTriggers = false
            };
        }

        private void OnEnable()
        {
            if (_logger != null) _logger.OnWindupStarted += HandleWindupStarted;
        }

        private void OnDisable()
        {
            if (_logger != null) _logger.OnWindupStarted -= HandleWindupStarted;
            RestoreNormalTime();
        }

        private void OnDestroy()
        {
            RestoreNormalTime();
        }

        private void Update()
        {
            if (IsSlowMoActive || TutorialZone.IsModalOpen || playerTransform == null || _seenIntros.Contains(enemyTypeId)) return;

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist > introTriggerDistance) return;
            if (!HasLineOfSight()) return;

            _seenIntros.Add(enemyTypeId);
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RunDiscoveryIntroRoutine());
        }

        private void HandleWindupStarted(bool isThrow)
        {
            if (_seenCombatSlowMo.Contains(enemyTypeId)) return;
            if (!isActiveAndEnabled || TutorialZone.IsModalOpen) return;

            _seenCombatSlowMo.Add(enemyTypeId);
            _seenIntros.Add(enemyTypeId);
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RunCombatSlowMoRoutine(isThrow));
        }

        private IEnumerator RunDiscoveryIntroRoutine()
        {
            while (StageFlowManager.IsPaused) yield return null;

            EnsureCameraFollow();
            IsSlowMoActive = true;
            ActiveSlowMoScale = introSlowMoScale;
            Time.timeScale = introSlowMoScale;
            Time.fixedDeltaTime = 0.02f * introSlowMoScale;

            TutorialZone.SetOverrideBanner(introBadge, introBody);

            float elapsed = 0f;
            while (elapsed < introDuration)
            {
                if (StageFlowManager.IsPaused)
                {
                    yield return null;
                    continue;
                }
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= 0.55f && WasDismissInputPressed()) break;
                yield return null;
            }

            RestoreNormalTime();
            _activeRoutine = null;
        }

        private IEnumerator RunCombatSlowMoRoutine(bool isThrow)
        {
            float preDelay = 0f;
            while (preDelay < 0.15f)
            {
                if (!StageFlowManager.IsPaused) preDelay += Time.unscaledDeltaTime;
                yield return null;
            }
            while (StageFlowManager.IsPaused) yield return null;

            EnsureCameraFollow();
            IsSlowMoActive = true;
            ActiveSlowMoScale = combatSlowMoScale;
            Time.timeScale = combatSlowMoScale;
            Time.fixedDeltaTime = 0.02f * combatSlowMoScale;

            TutorialZone.SetOverrideBanner(
                isThrow ? throwSlowMoBadge : meleeSlowMoBadge,
                isThrow ? throwSlowMoBody : meleeSlowMoBody);

            float elapsed = 0f;
            while (elapsed < combatSlowMoDuration)
            {
                if (StageFlowManager.IsPaused)
                {
                    yield return null;
                    continue;
                }
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= 0.25f && WasActionInputPressed()) break;
                yield return null;
            }

            RestoreNormalTime();
            _activeRoutine = null;
        }

        private bool HasLineOfSight()
        {
            Vector2 from = (Vector2)playerTransform.position + Vector2.up * 0.6f;
            Vector2 to = (Vector2)transform.position + Vector2.up * 1.4f;
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.05f) return true;

            int count = Physics2D.Raycast(from, delta / dist, _groundFilter, _losHits, dist);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _losHits[i].collider;
                if (col != null && !col.usedByEffector && col.GetComponent<PlatformEffector2D>() == null)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool WasDismissInputPressed()
        {
            bool key = Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.leftShiftKey.wasPressedThisFrame);
            bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return key || mouse;
        }

        private static bool WasActionInputPressed()
        {
            bool key = Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.leftShiftKey.wasPressedThisFrame);
            bool mouse = Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);
            return key || mouse;
        }

        private void EnsureCameraFollow()
        {
            if (_camFollow == null && Camera.main != null)
            {
                Camera.main.TryGetComponent(out _camFollow);
            }
        }

        private void RestoreNormalTime()
        {
            if (IsSlowMoActive)
            {
                IsSlowMoActive = false;
                ActiveSlowMoScale = 1f;
                if (!StageFlowManager.IsPaused)
                {
                    Time.timeScale = 1f;
                    Time.fixedDeltaTime = 0.02f;
                }
                if (_camFollow != null) _camFollow.ClearSpotlightFocus();
                TutorialZone.ClearOverrideBanner();
            }
        }
    }
}
