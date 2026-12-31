using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Trigger zone displaying first-time centered tutorial modals, large upper-center reminder banners, and camera focus.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TutorialZone : MonoBehaviour
    {
        [Header("Prompt Text")]
        [SerializeField] private string tutorialId = string.Empty;
        [SerializeField] private string modalTitle = string.Empty;
        [SerializeField] private bool showCenterModal = true;
        [SerializeField] private bool requireHornbillUnlocked;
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

        [Header("First-Encounter World Highlight")]
        [SerializeField] private bool useTargetHighlight;
        [SerializeField] private Vector2 highlightWorldPos;
        [SerializeField] private Vector2 highlightSize = new Vector2(2.2f, 2.2f);
        [SerializeField] private Color highlightColor = new Color(1f, 0.847f, 0.459f, 1f);
        [SerializeField] private Transform highlightTarget;
        [SerializeField] private Vector2 highlightTargetOffset;

        [Header("Center Tutorial Modal Binding")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Text modalTitleText;
        [SerializeField] private Text modalBodyText;
        [SerializeField] private Text modalContinueText;
        [SerializeField] private GameObject[] modalKeyPills;
        [SerializeField] private Text[] modalKeySeps;

        public static bool EnableCenterPauseModals = false;
        public static bool IsModalOpen => _modalOpen;
        public static bool IsModalBlockingInput => _modalOpen || Time.frameCount <= _lastDismissFrame + 1;

        private static readonly HashSet<string> _seenModals = new HashSet<string>();
        private static TutorialZone _activeZone;
        private static TutorialZone _fadeDriver;
        private static TutorialZone _activeModalZone;
        private static bool _hasOverride;
        private static string _overrideBadge = string.Empty;
        private static string _overrideBody = string.Empty;
        private static bool _modalOpen;
        private static float _modalOpenedRealtime;
        private static int _lastDismissFrame = -10;
        private static float _bannerHoldUntil;

        private static GameObject _highlightRig;
        private static readonly SpriteRenderer[] _bracketRenderers = new SpriteRenderer[4];
        private static SpriteRenderer _arrowRenderer;
        private static Sprite _bracketSprite;
        private static Sprite _arrowSprite;
        private static float _arrowBaseY;
        private static Color _activeHighlightColor = new Color(1f, 0.847f, 0.459f, 1f);

        private CameraFollow2D _camFollow;
        private bool _lastUnlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _seenModals.Clear();
            _activeZone = null;
            _fadeDriver = null;
            _activeModalZone = null;
            _hasOverride = false;
            _overrideBadge = string.Empty;
            _overrideBody = string.Empty;
            _modalOpen = false;
            EnableCenterPauseModals = false;
            _modalOpenedRealtime = 0f;
            _lastDismissFrame = -10;
            _bannerHoldUntil = 0f;
            _highlightRig = null;
            _bracketSprite = null;
            _arrowSprite = null;
            _arrowRenderer = null;
            for (int i = 0; i < _bracketRenderers.Length; i++) _bracketRenderers[i] = null;
        }

        public static void PreviewHighlight(Vector2 pos, Vector2 size, Color color)
        {
            ShowTargetHighlight(pos, size, color);
        }

        public static void ClearPreviewHighlight()
        {
            if (_highlightRig != null)
            {
                if (Application.isPlaying) _highlightRig.SetActive(false);
                else DestroyImmediate(_highlightRig);
            }
            _highlightRig = null;
            _arrowRenderer = null;
            for (int i = 0; i < _bracketRenderers.Length; i++) _bracketRenderers[i] = null;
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

        public static void CloseModalImmediate()
        {
            if (!_modalOpen) return;
            _modalOpen = false;
            EnableCenterPauseModals = false;
            _lastDismissFrame = Time.frameCount;
            if (_activeModalZone != null && _activeModalZone.modalRoot != null)
            {
                _activeModalZone.modalRoot.SetActive(false);
            }
            _activeModalZone = null;
            HideTargetHighlight();
            if (!EnemyIntroTutorial.IsSlowMoActive)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        private void Awake()
        {
            if (_fadeDriver == null) _fadeDriver = this;
            if (Camera.main != null) Camera.main.TryGetComponent(out _camFollow);
            if (modalRoot != null && !_modalOpen) modalRoot.SetActive(false);
            EnsureBannerTextFits(badgeText, 10);
            EnsureBannerTextFits(bodyText, 9);
        }

        private static void EnsureBannerTextFits(Text t, int minSize)
        {
            if (t == null) return;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            if (t.resizeTextMaxSize < t.fontSize) t.resizeTextMaxSize = Mathf.Max(minSize, t.fontSize);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void OnDestroy()
        {
            if (_activeZone == this) _activeZone = null;
            if (_fadeDriver == this) _fadeDriver = null;
            if (_activeModalZone == this) CloseModalImmediate();
        }

        private void Update()
        {
            if (_fadeDriver == null) _fadeDriver = this;
            if (_fadeDriver != this) return;

            if (_modalOpen)
            {
                UpdateOpenModal();
                if (bannerGroup != null) bannerGroup.alpha = 0f;
                return;
            }

            if (_highlightRig != null && _highlightRig.activeSelf && !_modalOpen)
            {
                float t = Time.unscaledTime;
                if (_arrowRenderer != null)
                {
                    _arrowRenderer.transform.localPosition = new Vector3(0f, _arrowBaseY + Mathf.Sin(t * 5.5f) * 0.16f, 0f);
                }
                float bAlpha = 0.65f + 0.30f * Mathf.Sin(t * 6f);
                Color bc = new Color(_activeHighlightColor.r, _activeHighlightColor.g, _activeHighlightColor.b, bAlpha);
                for (int i = 0; i < _bracketRenderers.Length; i++)
                {
                    if (_bracketRenderers[i] != null) _bracketRenderers[i].color = bc;
                }
            }

            if (bannerGroup == null) return;

            if (_hasOverride)
            {
                if (badgeText != null) badgeText.text = _overrideBadge;
                if (bodyText != null) bodyText.text = _overrideBody;
                EnsureBannerTextFits(badgeText, 10);
                EnsureBannerTextFits(bodyText, 9);
            }
            else if (_activeZone != null)
            {
                _activeZone.ApplyZoneBannerText();
            }

            bool showBanner = _hasOverride || _activeZone != null || Time.unscaledTime < _bannerHoldUntil;
            float targetAlpha = showBanner ? 1f : 0f;
            bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 5.5f);
        }

        private static void UpdateOpenModal()
        {
            if (_activeModalZone == null || _activeModalZone.modalRoot == null)
            {
                CloseModalImmediate();
                return;
            }

            if (_activeModalZone.modalContinueText != null)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
                Color c = _activeModalZone.modalContinueText.color;
                c.a = pulse;
                _activeModalZone.modalContinueText.color = c;
            }

            if (_highlightRig != null && _highlightRig.activeSelf)
            {
                float t = Time.unscaledTime;
                if (_arrowRenderer != null)
                {
                    _arrowRenderer.transform.localPosition = new Vector3(0f, _arrowBaseY + Mathf.Sin(t * 5.5f) * 0.16f, 0f);
                }
                float bAlpha = 0.72f + 0.28f * Mathf.Sin(t * 6f);
                Color bc = new Color(_activeHighlightColor.r, _activeHighlightColor.g, _activeHighlightColor.b, bAlpha);
                for (int i = 0; i < _bracketRenderers.Length; i++)
                {
                    if (_bracketRenderers[i] != null) _bracketRenderers[i].color = bc;
                }
            }

            if (Time.unscaledTime - _modalOpenedRealtime < 0.40f) return;

            bool dismissKey = Keyboard.current != null &&
                              (Keyboard.current.spaceKey.wasPressedThisFrame ||
                               Keyboard.current.enterKey.wasPressedThisFrame ||
                               Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                               Keyboard.current.escapeKey.wasPressedThisFrame);
            bool dismissClick = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (!dismissKey && !dismissClick) return;

            CloseModalImmediate();
            _bannerHoldUntil = Time.unscaledTime + 3.0f;
            GameJuice.Play(SfxId.UiClick, 0.68f, 0.02f);
        }

        private void OnTriggerEnter2D(Collider2D other) => ActivateForPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => ActivateForPlayer(other);

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent<OrangutanController>(out _)) return;
            if (_activeZone != this) return;

            _activeZone = null;
            HideTargetHighlight();
            if (_camFollow != null) _camFollow.ClearTutorialFocus();
        }

        private void ActivateForPlayer(Collider2D other)
        {
            if (!other.TryGetComponent(out OrangutanController player)) return;
            if (requireHornbillUnlocked && !player.HasHornbillSkill) return;

            _activeZone = this;
            _lastUnlocked = player.HasPythonSkill;
            _bannerHoldUntil = Time.unscaledTime + 2.2f;
            if (!_hasOverride) ApplyZoneBannerText();

            TryOpenCenterModal();
            if (!EnableCenterPauseModals && useTargetHighlight)
            {
                ShowTargetHighlight(GetHighlightWorldPos(), highlightSize, highlightColor);
            }

            if (_camFollow == null && Camera.main != null) Camera.main.TryGetComponent(out _camFollow);
            if (_camFollow != null) _camFollow.ClearTutorialFocus();
        }

        private void TryOpenCenterModal()
        {
            if (!EnableCenterPauseModals) return;
            if (!showCenterModal || modalRoot == null) return;
            if (_modalOpen || EnemyIntroTutorial.IsSlowMoActive || Time.timeScale <= 0.01f) return;

            bool swapText = _lastUnlocked && !string.IsNullOrEmpty(afterPythonMessage);
            string baseId = string.IsNullOrEmpty(tutorialId) ? gameObject.name : tutorialId;
            string activeId = swapText ? baseId + "_afterpy" : baseId;
            if (_seenModals.Contains(activeId)) return;

            _seenModals.Add(activeId);
            _activeModalZone = this;
            _modalOpen = true;
            _modalOpenedRealtime = Time.unscaledTime;

            string activeBadge = swapText && !string.IsNullOrEmpty(afterPythonKeyBadge) ? afterPythonKeyBadge : keyBadge;
            string activeBody = swapText ? afterPythonMessage : messageText;

            if (modalTitleText != null)
            {
                modalTitleText.text = string.IsNullOrEmpty(modalTitle) ? "TUTORIAL KONTROL" : modalTitle;
            }
            if (modalBodyText != null)
            {
                modalBodyText.text = activeBody;
            }
            PopulateModalKeycaps(activeBadge);

            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            if (modalKeyPills != null && modalKeyPills.Length > 0 && modalKeyPills[0] != null)
            {
                var rowRt = modalKeyPills[0].transform.parent as RectTransform;
                if (rowRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rowRt);
            }

            if (useTargetHighlight)
            {
                ShowTargetHighlight(GetHighlightWorldPos(), highlightSize, highlightColor);
            }
            else
            {
                HideTargetHighlight();
            }

            Time.timeScale = 0f;
            Time.fixedDeltaTime = 0.02f;
        }

        private Vector2 GetHighlightWorldPos() => highlightTarget != null ? (Vector2)highlightTarget.position + highlightTargetOffset : highlightWorldPos;

        private static void EnsureHighlightRig()
        {
            if (_highlightRig != null) return;

            EnsureHighlightSprites();
            _highlightRig = new GameObject("Tutorial_TargetHighlight");
            float[] angles = { 0f, -90f, 180f, 90f };
            for (int i = 0; i < 4; i++)
            {
                var bGo = new GameObject($"Corner_{i}");
                bGo.transform.SetParent(_highlightRig.transform, false);
                bGo.transform.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                var sr = bGo.AddComponent<SpriteRenderer>();
                sr.sprite = _bracketSprite;
                sr.sortingOrder = 60;
                _bracketRenderers[i] = sr;
            }

            var aGo = new GameObject("Arrow");
            aGo.transform.SetParent(_highlightRig.transform, false);
            _arrowRenderer = aGo.AddComponent<SpriteRenderer>();
            _arrowRenderer.sprite = _arrowSprite;
            _arrowRenderer.sortingOrder = 61;
            _highlightRig.SetActive(false);
        }

        private static void ShowTargetHighlight(Vector2 pos, Vector2 size, Color color)
        {
            EnsureHighlightRig();
            _activeHighlightColor = color;
            _highlightRig.transform.position = new Vector3(pos.x, pos.y, 0f);
            float hx = Mathf.Max(0.4f, size.x * 0.5f);
            float hy = Mathf.Max(0.4f, size.y * 0.5f);

            Vector3[] offsets =
            {
                new Vector3(-hx, hy, 0f),
                new Vector3(hx, hy, 0f),
                new Vector3(hx, -hy, 0f),
                new Vector3(-hx, -hy, 0f),
            };
            for (int i = 0; i < 4; i++)
            {
                if (_bracketRenderers[i] == null) continue;
                _bracketRenderers[i].transform.localPosition = offsets[i];
                _bracketRenderers[i].color = color;
            }

            _arrowBaseY = hy + 0.65f;
            if (_arrowRenderer != null)
            {
                _arrowRenderer.transform.localPosition = new Vector3(0f, _arrowBaseY, 0f);
                _arrowRenderer.color = color;
            }
            _highlightRig.SetActive(true);
        }

        private static void HideTargetHighlight()
        {
            if (_highlightRig != null)
            {
                _highlightRig.SetActive(false);
            }
        }

        private static void EnsureHighlightSprites()
        {
            if (_bracketSprite == null)
            {
                // 6x6 crisp corner bracket (top-left orientation)
                const int bs = 6;
                var bTex = new Texture2D(bs, bs, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                Color clear = new Color(0f, 0f, 0f, 0f);
                Color solid = Color.white;
                for (int y = 0; y < bs; y++)
                {
                    for (int x = 0; x < bs; x++)
                    {
                        bool on = y >= 4 || x <= 1;
                        bTex.SetPixel(x, y, on ? solid : clear);
                    }
                }
                bTex.Apply();
                _bracketSprite = Sprite.Create(bTex, new Rect(0, 0, bs, bs), new Vector2(0.5f, 0.5f), 16f);
            }

            if (_arrowSprite == null)
            {
                // 9x7 crisp downward pixel arrow
                const int aw = 9;
                const int ah = 7;
                var aTex = new Texture2D(aw, ah, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                Color clear = new Color(0f, 0f, 0f, 0f);
                Color solid = Color.white;
                string[] rows =
                {
                    "...XXX...",
                    "...XXX...",
                    "XXXXXXXXX",
                    ".XXXXXXX.",
                    "..XXXXX..",
                    "...XXX...",
                    "....X....",
                };
                for (int y = 0; y < ah; y++)
                {
                    string row = rows[ah - 1 - y];
                    for (int x = 0; x < aw; x++)
                    {
                        aTex.SetPixel(x, y, row[x] == 'X' ? solid : clear);
                    }
                }
                aTex.Apply();
                _arrowSprite = Sprite.Create(aTex, new Rect(0, 0, aw, ah), new Vector2(0.5f, 0.5f), 16f);
            }
        }

        private void PopulateModalKeycaps(string rawBadge)
        {
            if (modalKeyPills == null || modalKeyPills.Length == 0) return;

            var tokens = new List<string>(4);
            var seps = new List<string>(3);
            ParseBadgeTokens(rawBadge ?? string.Empty, tokens, seps);

            for (int i = 0; i < modalKeyPills.Length; i++)
            {
                if (modalKeyPills[i] == null) continue;
                bool active = i < tokens.Count;
                modalKeyPills[i].SetActive(active);
                if (!active) continue;

                var txt = modalKeyPills[i].GetComponentInChildren<Text>(true);
                if (txt != null) txt.text = tokens[i];
                var pillRt = modalKeyPills[i].GetComponent<RectTransform>();
                if (pillRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(pillRt);
            }

            if (modalKeySeps != null)
            {
                for (int i = 0; i < modalKeySeps.Length; i++)
                {
                    if (modalKeySeps[i] == null) continue;
                    bool active = i < tokens.Count - 1 && i < seps.Count;
                    modalKeySeps[i].gameObject.SetActive(active);
                    if (active) modalKeySeps[i].text = seps[i];
                }
            }
        }

        private static void ParseBadgeTokens(string raw, List<string> tokens, List<string> seps)
        {
            int start = 0;
            for (int i = 0; i < raw.Length && tokens.Count < 4; i++)
            {
                char ch = raw[i];
                if (ch == '•' || ch == '+')
                {
                    string part = raw.Substring(start, i - start).Trim();
                    if (part.Length > 0)
                    {
                        tokens.Add(part);
                        seps.Add(ch == '+' ? "+" : "•");
                    }
                    start = i + 1;
                }
            }

            if (tokens.Count < 4 && start < raw.Length)
            {
                string tail = raw.Substring(start).Trim();
                if (tail.Length > 0) tokens.Add(tail);
            }

            if (tokens.Count == 0 && !string.IsNullOrEmpty(raw))
            {
                tokens.Add(raw);
            }
        }

        private static string ReplaceMouseTerms(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Replace("LMB", "KLIK KIRI").Replace("RMB", "KLIK KANAN");
        }

        private void ApplyZoneBannerText()
        {
            bool swapText = _lastUnlocked && !string.IsNullOrEmpty(afterPythonMessage);
            if (badgeText != null)
            {
                string rawBadge = swapText && !string.IsNullOrEmpty(afterPythonKeyBadge) ? afterPythonKeyBadge : keyBadge;
                badgeText.text = ReplaceMouseTerms(rawBadge);
            }
            if (bodyText != null)
            {
                string rawBody = swapText ? afterPythonMessage : messageText;
                bodyText.text = ReplaceMouseTerms(rawBody);
            }
        }
    }
}
