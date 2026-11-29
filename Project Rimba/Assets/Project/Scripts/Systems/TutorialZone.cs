using UnityEngine;
using UnityEngine.UI;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Trigger zone displaying contextual tutorial keybind prompts and smooth camera zoom/focus.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TutorialZone : MonoBehaviour
    {
        [Header("Prompt Text")]
        [SerializeField] private string keyBadge = "A / D";
        [SerializeField] private string messageText = string.Empty;
        [SerializeField] private string afterPythonKeyBadge = string.Empty;
        [SerializeField] private string afterPythonMessage = string.Empty;

        [Header("Camera Zoom & Focus")]
        [SerializeField] private bool useCameraFocus;
        [SerializeField] private Vector2 focusWorldPoint;
        [SerializeField] private float focusOrthoSize = 6.6f;
        [SerializeField] private float focusBlend = 0.45f;
        [SerializeField] private bool useAfterPythonFocus;
        [SerializeField] private Vector2 afterPythonFocusPoint;
        [SerializeField] private float afterPythonOrthoSize = 7.4f;

        [Header("HUD Banner Binding")]
        [SerializeField] private CanvasGroup bannerGroup;
        [SerializeField] private Text badgeText;
        [SerializeField] private Text bodyText;

        private static TutorialZone _activeZone;
        private static TutorialZone _fadeDriver;
        private static bool _hasOverride;
        private static string _overrideBadge = string.Empty;
        private static string _overrideBody = string.Empty;
        private CameraFollow2D _camFollow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeZone = null;
            _fadeDriver = null;
            _hasOverride = false;
            _overrideBadge = string.Empty;
            _overrideBody = string.Empty;
        }

        public static void SetOverrideBanner(string badge, string body)
        {
            _hasOverride = true;
            _overrideBadge = badge ?? string.Empty;
            _overrideBody = body ?? string.Empty;
        }

        public static void ClearOverrideBanner()
        {
            _hasOverride = false;
            _overrideBadge = string.Empty;
            _overrideBody = string.Empty;
            if (_activeZone != null)
            {
                _activeZone.ApplyZoneBannerText();
            }
        }

        private void Awake()
        {
            if (_fadeDriver == null) _fadeDriver = this;
            if (Camera.main != null) Camera.main.TryGetComponent(out _camFollow);
        }

        private void OnDestroy()
        {
            if (_activeZone == this) _activeZone = null;
            if (_fadeDriver == this) _fadeDriver = null;
        }

        private void Update()
        {
            if (_fadeDriver == null) _fadeDriver = this;
            if (_fadeDriver != this || bannerGroup == null) return;

            if (_hasOverride)
            {
                if (badgeText != null) badgeText.text = _overrideBadge;
                if (bodyText != null) bodyText.text = _overrideBody;
            }
            else if (_activeZone != null)
            {
                _activeZone.ApplyZoneBannerText();
            }

            float targetAlpha = (_hasOverride || _activeZone != null) ? 1f : 0f;
            bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 5.5f);
        }

        private void OnTriggerEnter2D(Collider2D other) => ActivateForPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => ActivateForPlayer(other);

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent<OrangutanController>(out _)) return;
            if (_activeZone != this) return;

            _activeZone = null;
            if (_camFollow != null) _camFollow.ClearTutorialFocus();
        }

        private bool _lastUnlocked;

        private void ActivateForPlayer(Collider2D other)
        {
            if (!other.TryGetComponent(out OrangutanController player)) return;

            _activeZone = this;
            _lastUnlocked = player.HasPythonSkill;
            if (!_hasOverride) ApplyZoneBannerText();

            if (_camFollow == null && Camera.main != null) Camera.main.TryGetComponent(out _camFollow);
            if (_camFollow == null) return;

            if (_lastUnlocked && useAfterPythonFocus)
            {
                _camFollow.SetTutorialFocus(afterPythonFocusPoint, afterPythonOrthoSize, focusBlend);
            }
            else if (useCameraFocus)
            {
                _camFollow.SetTutorialFocus(focusWorldPoint, focusOrthoSize, focusBlend);
            }
            else
            {
                _camFollow.ClearTutorialFocus();
            }
        }

        private void ApplyZoneBannerText()
        {
            bool swapText = _lastUnlocked && !string.IsNullOrEmpty(afterPythonMessage);
            if (badgeText != null)
            {
                badgeText.text = swapText && !string.IsNullOrEmpty(afterPythonKeyBadge) ? afterPythonKeyBadge : keyBadge;
            }
            if (bodyText != null)
            {
                bodyText.text = swapText ? afterPythonMessage : messageText;
            }
        }
    }
}
