using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.UI
{
    public class HudController : MonoBehaviour
    {
        [Header("Data Sources")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerAdrenaline playerAdrenaline;
        [SerializeField] private OrangutanController playerController;

        [Header("UI Elements")]
        [SerializeField] private Image[] leafIcons;
        [SerializeField] private Image adrenalineFill;
        [SerializeField] private Image healProgressFill;
        [SerializeField] private Image pythonSkillIcon;
        [SerializeField] private Image hornbillSkillIcon;
        [SerializeField] private Sprite pythonPopupSprite;
        [SerializeField] private Sprite hornbillPopupSprite;

        [Header("Pixel UI & Feedback")]
        [SerializeField] private RectTransform hudClusterRoot;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Sprite fullLeafSprite;
        [SerializeField] private Sprite emptyLeafSprite;
        [SerializeField] private Image adrenalineTrailFill;
        [SerializeField] private GameObject healBarContainer;
        [SerializeField] private GameObject healReadyBadge;
        [SerializeField] private Font uiFont;

        [Header("Colors")]
        [SerializeField] private Color activeLeafColor = new Color(0.25f, 0.85f, 0.35f, 1f);
        [SerializeField] private Color lostLeafColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        [SerializeField] private Color unlockedSkillColor = Color.white;
        [SerializeField] private Color lockedSkillColor = new Color(0.28f, 0.30f, 0.32f, 0.55f);

        [Header("Skill Unlock Popup")]
        [SerializeField] private GameObject pythonPopupPanel;
        [SerializeField] private float popupDuration = 6f;

        [Header("Animal Dialogue Portraits")]
        [SerializeField] private Sprite pythonPortraitSprite;
        [SerializeField] private Sprite hornbillPortraitSprite;

        public static bool IsDialogueActive { get; private set; }
        public static event System.Action OnDialogueClosed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsDialogueActive = false;
            OnDialogueClosed = null;
        }

        [Header("Low HP Danger Vignette")]
        [SerializeField] private Image lowHpVignetteImage;
        [SerializeField] private Color lowHpGlowColor = new Color(0.9f, 0.08f, 0.08f, 1f);
        [SerializeField] private float lowHpPulseSpeed = 5.8f;
        [SerializeField] private float lowHpMinAlpha = 0.24f;
        [SerializeField] private float lowHpMaxAlpha = 0.68f;

        [Header("Burn Warning Vignette")]
        [SerializeField] private Color burnGlowColor = new Color(1f, 0.84f, 0.16f, 1f);
        [SerializeField] private float burnPulseSpeed = 8.2f;
        [SerializeField] private float burnMinAlpha = 0.14f;
        [SerializeField] private float burnMaxAlpha = 0.62f;

        private static readonly int PropIntensity = Shader.PropertyToID("_Intensity");
        private static readonly int PropUnscaledTime = Shader.PropertyToID("_UnscaledTime");
        private static readonly Color PortraitHurtFlash = new Color(0.90f, 0.30f, 0.30f, 1f);
        private static readonly Color PortraitBurnTint = new Color(1f, 0.58f, 0.32f, 1f);
        private static readonly Color BurnBadgeTint = new Color(1f, 0.62f, 0.35f, 1f);
        private static readonly Color PixelShadowColor = new Color(0.10f, 0.15f, 0.17f, 0.95f);

        private bool _hasShownPopup;
        private bool _hasShownHornbillPopup;
        private float _popupHideTime;
        private Image _popupIconImage;
        private Text _popupTitleText;
        private Text _popupSubtitleText;
        private bool _isCriticalHp;
        private bool _isBurning;
        private float _vignetteAlpha;
        private Color _activeVignetteColor;
        private Texture2D _runtimeVignetteTex;
        private Sprite _runtimeVignetteSprite;
        private Image _burnFlameOverlayImage;
        private Material _burnFlameMat;
        private float _burnOverlayAlpha;
        private GameObject _dialogueRoot;
        private RectTransform _dialogueBoxRect;
        private Image _dialoguePanelImage;
        private Image _dialoguePortraitFrameImage;
        private Image _dialogueNameTabImage;
        private Image _dialoguePortrait;
        private Text _dialogueSpeakerText;
        private Text _dialoguePageText;
        private Text _dialogueBodyText;
        private Text _dialoguePromptText;
        private GameObject _dialoguePromptBadge;
        private RectTransform _dialoguePromptBadgeRect;
        private string[] _dialogueLines;
        private int _dialogueLineIndex;
        private float _dialogueCharProgress;
        private int _dialogueLastCharCount = -1;
        private float _dialogueOpenAnimT = 1f;
        private float _dialogueInputUnlockTime;
        private float _preDialogueTimeScale = 1f;
        private const float DialogueBoxBaseY = 32f;
        private const float DialoguePromptBaseY = 22f;
        private static readonly Color HostilePanelTint = new Color(0.96f, 0.82f, 0.78f, 1f);
        private static readonly Color HostileTabTint = new Color(0.82f, 0.48f, 0.42f, 1f);
        private static readonly Color HostileFrameTint = new Color(0.95f, 0.74f, 0.68f, 1f);
        private struct WorldScoreSlot
        {
            public Text Label;
            public RectTransform Rect;
            public Vector3 WorldPos;
            public float Timer;
            public float Duration;
            public float DriftX;
            public Color BaseColor;
        }
        private CanvasGroup _stylePlaqueGroup;
        private Image _stylePlaqueBg;
        private Text _styleRankText;
        private Text _styleScoreText;
        private readonly WorldScoreSlot[] _worldPopups = new WorldScoreSlot[8];
        private RectTransform _hudCanvasRect;
        private string _sceneName = string.Empty;
        private bool _isTutorialScene;
        private string _currentLiveRank = "C";
        private float _displayedStyleScore;
        private int _lastDisplayedScoreInt = -1;
        private float _styleFlashTimer;
        private Text _healReadyBadgeText;
        private Image _healReadyBadgeImage;

        private bool _initializedHp;
        private int _lastHp;
        private int _lastMaxHp = 5;
        private float _lastAdrenaline;
        private float _hurtShakeTimer;
        private float _portraitFlashTimer;
        private Vector2 _clusterOrigin;
        private float[] _leafPulseTimers;

        private void Awake()
        {
            if (hudClusterRoot != null)
            {
                _clusterOrigin = hudClusterRoot.anchoredPosition;
            }
            if (healReadyBadge != null)
            {
                _healReadyBadgeText = healReadyBadge.GetComponentInChildren<Text>(true);
                _healReadyBadgeImage = healReadyBadge.GetComponent<Image>();
            }
            if (pythonPopupPanel != null)
            {
                _popupIconImage = pythonPopupPanel.transform.Find("Icon")?.GetComponent<Image>();
                _popupTitleText = pythonPopupPanel.transform.Find("Title")?.GetComponent<Text>();
                _popupSubtitleText = pythonPopupPanel.transform.Find("Subtitle")?.GetComponent<Text>();
            }

            _leafPulseTimers = new float[leafIcons != null ? leafIcons.Length : 0];
            if (lowHpVignetteImage == null)
            {
                CreateRuntimeLowHpVignette();
            }
            CreateBurnFlameOverlay();
            CreateAnimalDialogueBox();
            CreateStylePopupText();
            UpgradeControlsHudMouseIcons();
        }

        private void UpgradeControlsHudMouseIcons()
        {
            Transform strip = transform.Find("Controls_HUD_Strip");
            if (strip == null) return;

            Sprite mouseLeft = Resources.Load<Sprite>("UI/ui_mouse_left");
            Sprite mouseRight = Resources.Load<Sprite>("UI/ui_mouse_right");

            foreach (Transform item in strip)
            {
                Transform pill = item.Find("KeyPill");
                if (pill == null) continue;
                Transform txtTf = pill.Find("Key_Text");
                if (txtTf == null || !txtTf.TryGetComponent(out Text keyTxt)) continue;

                string label = (keyTxt.text ?? string.Empty).Trim().ToUpperInvariant();
                if (label != "LMB" && label != "RMB") continue;

                bool isLeft = label == "LMB";
                Sprite icon = isLeft ? mouseLeft : mouseRight;
                keyTxt.text = isLeft ? "KIRI" : "KANAN";
                keyTxt.fontSize = 14;
                keyTxt.alignment = TextAnchor.MiddleCenter;
                var txtRt = txtTf as RectTransform;
                if (txtRt != null)
                {
                    txtRt.offsetMin = new Vector2(24f, 0f);
                    txtRt.offsetMax = new Vector2(-4f, 0f);
                }

                if (icon != null && pill.Find("MouseIcon") == null)
                {
                    var iconGo = new GameObject("MouseIcon");
                    iconGo.transform.SetParent(pill, false);
                    var iconRt = iconGo.AddComponent<RectTransform>();
                    iconRt.anchorMin = new Vector2(0f, 0.5f);
                    iconRt.anchorMax = new Vector2(0f, 0.5f);
                    iconRt.pivot = new Vector2(0f, 0.5f);
                    iconRt.anchoredPosition = new Vector2(6f, 0f);
                    iconRt.sizeDelta = new Vector2(18f, 22f);
                    var iconImg = iconGo.AddComponent<Image>();
                    iconImg.sprite = icon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }
            }
        }

        private void CreateBurnFlameOverlay()
        {
            Shader shader = Resources.Load<Shader>("Shaders/BurnEdgeFlameUI") ?? Shader.Find("ProjectRimba/UI/BurnEdgeFlame");
            if (shader == null) return;

            _burnFlameMat = new Material(shader);
            var go = new GameObject("BurnFlame_Overlay");
            go.transform.SetParent(transform, false);
            go.transform.SetSiblingIndex(Mathf.Min(1, transform.childCount - 1));
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _burnFlameOverlayImage = go.AddComponent<Image>();
            _burnFlameOverlayImage.material = _burnFlameMat;
            _burnFlameOverlayImage.color = Color.white;
            _burnFlameOverlayImage.raycastTarget = false;
            _burnFlameOverlayImage.enabled = false;
        }

        private void OnDestroy()
        {
            if (IsDialogueActive)
            {
                IsDialogueActive = false;
                Time.timeScale = _preDialogueTimeScale;
            }
            if (_burnFlameMat != null) Destroy(_burnFlameMat);
            if (_runtimeVignetteSprite != null) Destroy(_runtimeVignetteSprite);
            if (_runtimeVignetteTex != null) Destroy(_runtimeVignetteTex);
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdateHealth;
                playerHealth.OnBurnChanged += UpdateBurnStatus;
            }
            if (playerAdrenaline != null)
            {
                playerAdrenaline.OnAdrenalineChanged += UpdateAdrenaline;
                playerAdrenaline.OnHealProgress += UpdateHealProgress;
            }
            if (playerController != null)
            {
                playerController.OnPythonUnlockedChanged += UpdatePythonSkill;
                playerController.OnHornbillUnlockedChanged += UpdateHornbillSkill;
            }
            StyleTracker.OnStylePopupWorld += ShowStylePopupWorld;
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                UpdateHealth(playerHealth.CurrentSegments, playerHealth.MaxSegments);
                UpdateBurnStatus(playerHealth.IsBurning);
            }
            if (playerAdrenaline != null)
            {
                UpdateAdrenaline(playerAdrenaline.CurrentAdrenaline, playerAdrenaline.MaxAdrenaline);
                UpdateHealProgress(0f);
            }
            if (playerController != null)
            {
                UpdatePythonSkill(playerController.HasPythonSkill);
                UpdateHornbillSkill(playerController.HasHornbillSkill);
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHealth;
                playerHealth.OnBurnChanged -= UpdateBurnStatus;
            }

            if (playerAdrenaline != null)
            {
                playerAdrenaline.OnAdrenalineChanged -= UpdateAdrenaline;
                playerAdrenaline.OnHealProgress -= UpdateHealProgress;
            }
            if (playerController != null)
            {
                playerController.OnPythonUnlockedChanged -= UpdatePythonSkill;
                playerController.OnHornbillUnlockedChanged -= UpdateHornbillSkill;
            }
            StyleTracker.OnStylePopupWorld -= ShowStylePopupWorld;
        }

        private void UpdateHealth(int current, int max)
        {
            _isCriticalHp = current == 1;
            int prevHp = _lastHp;
            _lastHp = current;
            _lastMaxHp = max;

            if (_initializedHp && current != prevHp)
            {
                if (current < prevHp)
                {
                    _hurtShakeTimer = 0.22f;
                    _portraitFlashTimer = 0.18f;
                }

                int lo = Mathf.Min(current, prevHp);
                int hi = Mathf.Max(current, prevHp);
                if (_leafPulseTimers != null)
                {
                    for (int i = lo; i < hi && i < _leafPulseTimers.Length; i++)
                    {
                        _leafPulseTimers[i] = 0.25f;
                    }
                }
            }
            _initializedHp = true;

            if (leafIcons != null)
            {
                bool useSprites = fullLeafSprite != null && emptyLeafSprite != null;
                for (int i = 0; i < leafIcons.Length; i++)
                {
                    if (leafIcons[i] == null) continue;
                    leafIcons[i].gameObject.SetActive(i < max);
                    bool filled = i < current;
                    if (useSprites)
                    {
                        leafIcons[i].sprite = filled ? fullLeafSprite : emptyLeafSprite;
                        leafIcons[i].color = Color.white;
                    }
                    else
                    {
                        leafIcons[i].color = filled ? activeLeafColor : lostLeafColor;
                    }
                }
            }

            RefreshHealReadyBadge();
        }

        private void UpdateAdrenaline(float current, float max)
        {
            _lastAdrenaline = current;
            if (adrenalineFill != null && max > 0f)
            {
                float ratio = Mathf.Clamp01(current / max);
                adrenalineFill.fillAmount = ratio;
                if (adrenalineTrailFill != null && ratio > adrenalineTrailFill.fillAmount)
                {
                    adrenalineTrailFill.fillAmount = ratio;
                }
            }

            RefreshHealReadyBadge();
        }

        private void UpdateHealProgress(float progress)
        {
            if (healProgressFill != null)
            {
                healProgressFill.fillAmount = progress;
            }
            if (healBarContainer != null)
            {
                healBarContainer.SetActive(progress > 0.005f);
            }
        }

        private void UpdateBurnStatus(bool burning)
        {
            _isBurning = burning;
            RefreshHealReadyBadge();
        }

        private void RefreshHealReadyBadge()
        {
            if (healReadyBadge == null) return;
            bool ready = _lastAdrenaline >= 40f && _lastHp > 0 && (_lastHp < _lastMaxHp || _isBurning);
            if (healReadyBadge.activeSelf != ready)
            {
                healReadyBadge.SetActive(ready);
            }
            if (ready)
            {
                if (_healReadyBadgeText != null) _healReadyBadgeText.text = _isBurning ? "PADAM [E]" : "HEAL [E]";
                if (_healReadyBadgeImage != null) _healReadyBadgeImage.color = _isBurning ? BurnBadgeTint : Color.white;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (IsDialogueActive)
            {
                UpdateAnimalDialogue(dt);
                return;
            }

            if (pythonPopupPanel != null && pythonPopupPanel.activeSelf && Time.unscaledTime >= _popupHideTime)
            {
                pythonPopupPanel.SetActive(false);
            }

            if (adrenalineTrailFill != null && adrenalineFill != null)
            {
                adrenalineTrailFill.fillAmount = Mathf.MoveTowards(
                    adrenalineTrailFill.fillAmount, adrenalineFill.fillAmount, dt * 0.85f);
            }

            if (hudClusterRoot != null)
            {
                if (_hurtShakeTimer > 0f)
                {
                    _hurtShakeTimer = Mathf.Max(0f, _hurtShakeTimer - dt);
                    float decay = _hurtShakeTimer / 0.22f;
                    float ox = Mathf.Sin(Time.unscaledTime * 68f) * 6f * decay;
                    float oy = Mathf.Cos(Time.unscaledTime * 54f) * 4f * decay;
                    hudClusterRoot.anchoredPosition = _clusterOrigin + new Vector2(ox, oy);
                }
                else if (hudClusterRoot.anchoredPosition != _clusterOrigin)
                {
                    hudClusterRoot.anchoredPosition = _clusterOrigin;
                }
            }

            if (portraitImage != null)
            {
                if (_portraitFlashTimer > 0f)
                {
                    _portraitFlashTimer = Mathf.Max(0f, _portraitFlashTimer - dt);
                    portraitImage.color = Color.Lerp(_isBurning ? PortraitBurnTint : Color.white, PortraitHurtFlash, _portraitFlashTimer / 0.18f);
                }
                else if (_isBurning)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    portraitImage.color = Color.Lerp(Color.white, PortraitBurnTint, 0.45f + 0.55f * pulse);
                }
                else if (portraitImage.color != Color.white)
                {
                    portraitImage.color = Color.white;
                }
            }

            if (leafIcons != null && _leafPulseTimers != null)
            {
                for (int i = 0; i < leafIcons.Length && i < _leafPulseTimers.Length; i++)
                {
                    if (_leafPulseTimers[i] <= 0f || leafIcons[i] == null) continue;
                    _leafPulseTimers[i] = Mathf.Max(0f, _leafPulseTimers[i] - dt);
                    float s = 1f + 0.28f * (_leafPulseTimers[i] / 0.25f);
                    leafIcons[i].transform.localScale = new Vector3(s, s, 1f);
                }
            }

            if (healReadyBadge != null && healReadyBadge.activeSelf)
            {
                float s = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6.5f);
                healReadyBadge.transform.localScale = new Vector3(s, s, 1f);
            }

            bool hasBurnShader = _burnFlameMat != null && _burnFlameOverlayImage != null;
            if (lowHpVignetteImage != null)
            {
                if (_isCriticalHp && _isBurning && !hasBurnShader)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * burnPulseSpeed);
                    _activeVignetteColor = Color.Lerp(lowHpGlowColor, burnGlowColor, pulse);
                    _vignetteAlpha = Mathf.Lerp(lowHpMinAlpha, lowHpMaxAlpha, pulse);
                }
                else if (_isCriticalHp)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * lowHpPulseSpeed);
                    _activeVignetteColor = lowHpGlowColor;
                    _vignetteAlpha = Mathf.Lerp(lowHpMinAlpha, lowHpMaxAlpha, pulse);
                }
                else if (_isBurning && !hasBurnShader)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * burnPulseSpeed);
                    _activeVignetteColor = burnGlowColor;
                    _vignetteAlpha = Mathf.Lerp(burnMinAlpha, burnMaxAlpha, pulse);
                }
                else
                {
                    _vignetteAlpha = Mathf.MoveTowards(_vignetteAlpha, 0f, dt * 3.5f);
                }

                lowHpVignetteImage.enabled = _vignetteAlpha > 0.005f;
                if (lowHpVignetteImage.enabled)
                {
                    lowHpVignetteImage.color = new Color(_activeVignetteColor.r, _activeVignetteColor.g, _activeVignetteColor.b, _vignetteAlpha);
                }
            }

            if (hasBurnShader)
            {
                _burnOverlayAlpha = Mathf.MoveTowards(_burnOverlayAlpha, _isBurning ? 1f : 0f, dt * (_isBurning ? 4.0f : 3.0f));
                bool showOverlay = _burnOverlayAlpha > 0.005f;
                _burnFlameOverlayImage.enabled = showOverlay;
                if (showOverlay)
                {
                    _burnFlameMat.SetFloat(PropIntensity, _burnOverlayAlpha);
                    _burnFlameMat.SetFloat(PropUnscaledTime, Time.unscaledTime);
                }
            }

            UpdateStyleHud(dt);
        }

        private void UpdateStyleHud(float dt)
        {
            if (_stylePlaqueGroup != null)
            {
                float targetAlpha = (!_isTutorialScene && StyleTracker.StyleScore > 0) ? 1f : 0f;
                _stylePlaqueGroup.alpha = Mathf.MoveTowards(_stylePlaqueGroup.alpha, targetAlpha, dt * 6f);
            }

            if (_styleScoreText != null)
            {
                _displayedStyleScore = Mathf.MoveTowards(_displayedStyleScore, StyleTracker.StyleScore, Mathf.Max(260f, Mathf.Abs(StyleTracker.StyleScore - _displayedStyleScore) * 6f) * dt);
                int scoreInt = Mathf.RoundToInt(_displayedStyleScore);
                if (scoreInt != _lastDisplayedScoreInt)
                {
                    _lastDisplayedScoreInt = scoreInt;
                    _styleScoreText.text = scoreInt.ToString();
                }
            }

            if (_styleRankText != null)
            {
                Vector3 targetScale = _currentLiveRank == "S"
                    ? Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f))
                    : Vector3.one;
                _styleRankText.transform.localScale = Vector3.Lerp(_styleRankText.transform.localScale, targetScale, Mathf.Clamp01(12f * dt));
            }

            if (_stylePlaqueBg != null && _styleFlashTimer > 0f)
            {
                _styleFlashTimer = Mathf.Max(0f, _styleFlashTimer - dt);
                float t = Mathf.Clamp01(_styleFlashTimer / 0.35f);
                _stylePlaqueBg.color = Color.Lerp(new Color(0.28f, 0.21f, 0.14f, 0.92f), new Color(1f, 0.85f, 0.35f, 0.95f), t);
            }

            Camera cam = Camera.main;
            Vector2 canvasSize = _hudCanvasRect != null ? _hudCanvasRect.rect.size : new Vector2(1920f, 1080f);
            for (int i = 0; i < _worldPopups.Length; i++)
            {
                if (_worldPopups[i].Label == null || _worldPopups[i].Timer <= 0f) continue;
                _worldPopups[i].Timer -= dt;
                if (_worldPopups[i].Timer <= 0f)
                {
                    _worldPopups[i].Label.enabled = false;
                    continue;
                }

                float progress = 1f - Mathf.Clamp01(_worldPopups[i].Timer / Mathf.Max(0.01f, _worldPopups[i].Duration));
                float alpha = progress > 0.6f ? Mathf.Clamp01(1f - (progress - 0.6f) / 0.4f) : 1f;
                Color c = _worldPopups[i].BaseColor;
                c.a = alpha;
                _worldPopups[i].Label.color = c;
                _worldPopups[i].Label.transform.localScale = Vector3.Lerp(_worldPopups[i].Label.transform.localScale, Vector3.one, Mathf.Clamp01(14f * dt));

                if (cam != null)
                {
                    float rise = progress * 1.35f;
                    Vector3 vp = cam.WorldToViewportPoint(_worldPopups[i].WorldPos + new Vector3(_worldPopups[i].DriftX * progress, rise, 0f));
                    float cx = Mathf.Clamp((vp.x - 0.5f) * canvasSize.x, -canvasSize.x * 0.45f, canvasSize.x * 0.45f);
                    float cy = Mathf.Clamp((vp.y - 0.5f) * canvasSize.y, -canvasSize.y * 0.45f, canvasSize.y * 0.45f);
                    _worldPopups[i].Rect.anchoredPosition = new Vector2(cx, cy);
                }
            }
        }

        private void SpawnWorldScorePopup(string text, Vector3 worldPos, Color color, float duration = 0.90f, float startScale = 1.35f)
        {
            int idx = -1;
            float lowestTimer = float.MaxValue;
            for (int i = 0; i < _worldPopups.Length; i++)
            {
                if (_worldPopups[i].Label == null) continue;
                if (_worldPopups[i].Timer <= 0f)
                {
                    idx = i;
                    break;
                }
                if (_worldPopups[i].Timer < lowestTimer)
                {
                    lowestTimer = _worldPopups[i].Timer;
                    idx = i;
                }
            }
            if (idx < 0) return;

            _worldPopups[idx].WorldPos = worldPos;
            _worldPopups[idx].DriftX = Random.Range(-0.35f, 0.35f);
            _worldPopups[idx].Duration = duration;
            _worldPopups[idx].Timer = duration;
            _worldPopups[idx].BaseColor = color;
            _worldPopups[idx].Label.text = text;
            _worldPopups[idx].Label.color = color;
            _worldPopups[idx].Label.transform.localScale = new Vector3(startScale, startScale, 1f);
            _worldPopups[idx].Label.enabled = true;

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector2 canvasSize = _hudCanvasRect != null ? _hudCanvasRect.rect.size : new Vector2(1920f, 1080f);
                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                float cx = Mathf.Clamp((vp.x - 0.5f) * canvasSize.x, -canvasSize.x * 0.45f, canvasSize.x * 0.45f);
                float cy = Mathf.Clamp((vp.y - 0.5f) * canvasSize.y, -canvasSize.y * 0.45f, canvasSize.y * 0.45f);
                _worldPopups[idx].Rect.anchoredPosition = new Vector2(cx, cy);
            }
        }

        private void ShowStylePopupWorld(string label, int points, string category, Vector3 worldPos, bool hasWorldPos)
        {
            if (_isTutorialScene) return;

            Vector3 spawnPos = hasWorldPos
                ? worldPos
                : (playerController != null ? playerController.transform.position + Vector3.up * 1.8f : Vector3.zero);

            Color catColor = category switch
            {
                "parry" or "momentum" or "dash_strike" or "boss" or "roar" or "stagger" or "phase" => new Color(1f, 0.85f, 0.32f, 1f),
                "python_pull" or "python_slam" or "python_zip" => new Color(0.36f, 0.96f, 0.64f, 1f),
                "domino" or "hazard_kill" or "env" or "ring_out" => new Color(1f, 0.54f, 0.22f, 1f),
                _ => new Color(1f, 0.89f, 0.58f, 1f)
            };

            SpawnWorldScorePopup($"{label} +{points}", spawnPos, catColor);
            GameJuice.Burst(spawnPos, catColor, 5, 3.2f, 0.14f);

            string newRank = StyleTracker.GetLiveStyleRank(_sceneName);
            if (StyleTracker.RankToTier(newRank) > StyleTracker.RankToTier(_currentLiveRank))
            {
                _currentLiveRank = newRank;
                Color rankCol = StyleTracker.GetRankColor(newRank);
                if (_styleRankText != null)
                {
                    _styleRankText.text = newRank;
                    _styleRankText.color = rankCol;
                    _styleRankText.transform.localScale = new Vector3(1.7f, 1.7f, 1f);
                }
                _styleFlashTimer = 0.35f;
                GameJuice.Play(SfxId.EnvCheckpoint, 0.55f, 0.06f);
                Vector3 playerPos = playerController != null ? playerController.transform.position + Vector3.up * 2.2f : spawnPos + Vector3.up * 0.6f;
                SpawnWorldScorePopup($"RANK UP! {newRank}", playerPos, rankCol, 1.15f, 1.55f);
            }
        }

        private void CreateStylePopupText()
        {
            _sceneName = SceneManager.GetActiveScene().name;
            _isTutorialScene = _sceneName == "Stage_0_Tutorial";
            _currentLiveRank = "C";
            _displayedStyleScore = 0f;
            _lastDisplayedScoreInt = -1;

            Font fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? uiFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font fontReg = Resources.Load<Font>("UI/Silkscreen-Regular") ?? fontBold;
            Sprite plaqueSprite = Resources.Load<Sprite>("UI/ui_panel_plaque");

            var plaqueGo = new GameObject("StyleHud_Plaque");
            plaqueGo.transform.SetParent(transform, false);
            _hudCanvasRect = transform as RectTransform;
            var pRect = plaqueGo.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(1f, 1f);
            pRect.anchorMax = new Vector2(1f, 1f);
            pRect.pivot = new Vector2(1f, 1f);
            pRect.anchoredPosition = new Vector2(-28f, -104f);
            pRect.sizeDelta = new Vector2(232f, 64f);

            _stylePlaqueGroup = plaqueGo.AddComponent<CanvasGroup>();
            _stylePlaqueGroup.alpha = 0f;
            _stylePlaqueGroup.blocksRaycasts = false;
            _stylePlaqueGroup.interactable = false;

            _stylePlaqueBg = plaqueGo.AddComponent<Image>();
            if (plaqueSprite != null)
            {
                _stylePlaqueBg.sprite = plaqueSprite;
                _stylePlaqueBg.type = Image.Type.Sliced;
            }
            _stylePlaqueBg.color = new Color(0.28f, 0.21f, 0.14f, 0.92f);
            _stylePlaqueBg.raycastTarget = false;

            var rankGo = new GameObject("StyleRank_Letter");
            rankGo.transform.SetParent(plaqueGo.transform, false);
            var rRect = rankGo.AddComponent<RectTransform>();
            rRect.anchorMin = new Vector2(0f, 0.5f);
            rRect.anchorMax = new Vector2(0f, 0.5f);
            rRect.pivot = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(40f, 0f);
            rRect.sizeDelta = new Vector2(56f, 52f);
            _styleRankText = rankGo.AddComponent<Text>();
            _styleRankText.font = fontBold;
            _styleRankText.fontSize = 36;
            _styleRankText.alignment = TextAnchor.MiddleCenter;
            _styleRankText.color = StyleTracker.GetRankColor("C");
            _styleRankText.text = "C";
            _styleRankText.raycastTarget = false;
            var rShadow = rankGo.AddComponent<Shadow>();
            rShadow.effectColor = PixelShadowColor;
            rShadow.effectDistance = new Vector2(2f, -2f);

            var lblGo = new GameObject("Style_Label");
            lblGo.transform.SetParent(plaqueGo.transform, false);
            var lRect = lblGo.AddComponent<RectTransform>();
            lRect.anchorMin = new Vector2(1f, 1f);
            lRect.anchorMax = new Vector2(1f, 1f);
            lRect.pivot = new Vector2(1f, 1f);
            lRect.anchoredPosition = new Vector2(-14f, -8f);
            lRect.sizeDelta = new Vector2(130f, 18f);
            var lblText = lblGo.AddComponent<Text>();
            lblText.font = fontReg;
            lblText.fontSize = 12;
            lblText.alignment = TextAnchor.MiddleRight;
            lblText.color = new Color(0.86f, 0.80f, 0.64f, 0.90f);
            lblText.text = "STYLE";
            lblText.raycastTarget = false;

            var scoreGo = new GameObject("Style_Score");
            scoreGo.transform.SetParent(plaqueGo.transform, false);
            var sRect = scoreGo.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(1f, 0f);
            sRect.anchorMax = new Vector2(1f, 0f);
            sRect.pivot = new Vector2(1f, 0f);
            sRect.anchoredPosition = new Vector2(-14f, 8f);
            sRect.sizeDelta = new Vector2(145f, 32f);
            _styleScoreText = scoreGo.AddComponent<Text>();
            _styleScoreText.font = fontBold;
            _styleScoreText.fontSize = 22;
            _styleScoreText.alignment = TextAnchor.MiddleRight;
            _styleScoreText.color = new Color(1f, 0.92f, 0.68f, 1f);
            _styleScoreText.text = "0";
            _styleScoreText.raycastTarget = false;
            var sShadow = scoreGo.AddComponent<Shadow>();
            sShadow.effectColor = PixelShadowColor;
            sShadow.effectDistance = new Vector2(2f, -2f);

            for (int i = 0; i < _worldPopups.Length; i++)
            {
                var pGo = new GameObject($"WorldScorePopup_{i}");
                pGo.transform.SetParent(transform, false);
                var wpRect = pGo.AddComponent<RectTransform>();
                wpRect.anchorMin = new Vector2(0.5f, 0.5f);
                wpRect.anchorMax = new Vector2(0.5f, 0.5f);
                wpRect.pivot = new Vector2(0.5f, 0.5f);
                wpRect.anchoredPosition = Vector2.zero;
                wpRect.sizeDelta = new Vector2(360f, 36f);

                var pText = pGo.AddComponent<Text>();
                pText.font = fontBold;
                pText.fontSize = 18;
                pText.alignment = TextAnchor.MiddleCenter;
                pText.color = new Color(1f, 0.85f, 0.32f, 1f);
                pText.raycastTarget = false;
                pText.enabled = false;

                var outline = pGo.AddComponent<Outline>();
                outline.effectColor = new Color(0.11f, 0.08f, 0.06f, 0.95f);
                outline.effectDistance = new Vector2(2f, -2f);

                var pShadow = pGo.AddComponent<Shadow>();
                pShadow.effectColor = PixelShadowColor;
                pShadow.effectDistance = new Vector2(2f, -2f);

                _worldPopups[i] = new WorldScoreSlot
                {
                    Label = pText,
                    Rect = wpRect,
                    Timer = 0f,
                    Duration = 0.90f,
                    BaseColor = pText.color
                };
            }
        }

        private void CreateRuntimeLowHpVignette()
        {
            const int size = 64;
            _runtimeVignetteTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x - half) / half);
                    float ny = Mathf.Abs((y - half) / half);
                    float edge = Mathf.Max(nx, ny);
                    float alpha = Mathf.Pow(Mathf.InverseLerp(0.42f, 1.0f, edge), 1.65f);
                    _runtimeVignetteTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            _runtimeVignetteTex.Apply();
            _runtimeVignetteSprite = Sprite.Create(_runtimeVignetteTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));

            var go = new GameObject("LowHpVignette_Overlay");
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            lowHpVignetteImage = go.AddComponent<Image>();
            lowHpVignetteImage.sprite = _runtimeVignetteSprite;
            lowHpVignetteImage.type = Image.Type.Simple;
            lowHpVignetteImage.preserveAspect = false;
            lowHpVignetteImage.raycastTarget = false;
            lowHpVignetteImage.enabled = false;
        }

        public void HidePythonPopup()
        {
            if (pythonPopupPanel != null) pythonPopupPanel.SetActive(false);
        }

        private void UpdatePythonSkill(bool unlocked)
        {
            if (pythonSkillIcon != null)
            {
                pythonSkillIcon.color = unlocked ? unlockedSkillColor : lockedSkillColor;
            }
            if (unlocked && !_hasShownPopup && Time.timeSinceLevelLoad > 0.25f)
            {
                _hasShownPopup = true;
                StartAnimalDialogue(
                    pythonPortraitSprite != null ? pythonPortraitSprite : pythonPopupSprite,
                    "ULAR PITON TEKKA",
                    new Color(0.490f, 0.910f, 0.549f, 1f),
                    new[]
                    {
                        "TERIMA KASIH, SAHABAT RIMBA! PARA PEMBALAK ITU MENGURUNGKU DI GUDANG INI.",
                        "AKU AKAN IKUT DENGANMU. ARAHKAN KURSOR KE DAHAN LALU [KLIK KANAN] UNTUK MENGAYUN JAUH!",
                        "ARAHKAN [KLIK KANAN] KE MUSUH UNTUK MENARIK ATAU MENERJANG, LALU [KLIK KIRI] UNTUK BANTING!"
                    });
            }
        }

        private void UpdateHornbillSkill(bool unlocked)
        {
            if (hornbillSkillIcon != null)
            {
                hornbillSkillIcon.color = unlocked ? unlockedSkillColor : lockedSkillColor;
            }
            if (unlocked && !_hasShownHornbillPopup && Time.timeSinceLevelLoad > 0.25f)
            {
                _hasShownHornbillPopup = true;
                StartAnimalDialogue(
                    hornbillPortraitSprite != null ? hornbillPortraitSprite : hornbillPopupSprite,
                    "BURUNG ENGGANG TEKKA",
                    new Color(1f, 0.847f, 0.459f, 1f),
                    new[]
                    {
                        "AKHIRNYA AKU BEBAS DARI MENARA API INI! TERIMA KASIH TELAH MEMANJAT SEJAUH INI.",
                        "TERIMALAH DORONGAN SAYAPKU: TEKAN [SPACE] LAGI DI UDARA UNTUK LOMPAT GANDA!",
                        "TEKAN [SHIFT] DI UDARA UNTUK AIR DASH MENEMBUS CELAH API DAN MUSUH!"
                    });
            }
        }

        private void CreateAnimalDialogueBox()
        {
            Font fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? uiFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font fontReg = Resources.Load<Font>("UI/Silkscreen-Regular") ?? fontBold;
            Sprite modalSprite = Resources.Load<Sprite>("UI/ui_panel_modal");
            Sprite woodTabSprite = Resources.Load<Sprite>("UI/ui_button_wood");
            Sprite portFrameSprite = Resources.Load<Sprite>("UI/ui_portrait_frame");
            Sprite keycapSprite = Resources.Load<Sprite>("UI/ui_keycap_pill");

            _dialogueRoot = new GameObject("AnimalDialogue_Root");
            _dialogueRoot.transform.SetParent(transform, false);
            var rootRt = _dialogueRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Subtle dark scrim so the jungle scene stays alive behind the dialogue
            var scrim = _dialogueRoot.AddComponent<Image>();
            scrim.color = new Color(0.05f, 0.08f, 0.10f, 0.24f);
            scrim.raycastTarget = true;

            // Centered 9-sliced Bornean timber dialogue box
            var boxGo = new GameObject("Dialogue_Box");
            boxGo.transform.SetParent(_dialogueRoot.transform, false);
            _dialogueBoxRect = boxGo.AddComponent<RectTransform>();
            _dialogueBoxRect.anchorMin = new Vector2(0.5f, 0f);
            _dialogueBoxRect.anchorMax = new Vector2(0.5f, 0f);
            _dialogueBoxRect.pivot = new Vector2(0.5f, 0f);
            _dialogueBoxRect.anchoredPosition = new Vector2(0f, DialogueBoxBaseY);
            _dialogueBoxRect.sizeDelta = new Vector2(1380f, 224f);
            _dialoguePanelImage = boxGo.AddComponent<Image>();
            if (modalSprite != null)
            {
                _dialoguePanelImage.sprite = modalSprite;
                _dialoguePanelImage.type = Image.Type.Sliced;
                _dialoguePanelImage.color = Color.white;
            }
            else
            {
                _dialoguePanelImage.color = new Color(0.102f, 0.149f, 0.169f, 0.96f);
            }
            _dialoguePanelImage.raycastTarget = true;

            // Overlapping carved wood portrait frame rising above the top edge
            var frameGo = new GameObject("Dialogue_PortraitFrame");
            frameGo.transform.SetParent(boxGo.transform, false);
            var frameRt = frameGo.AddComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0f, 0f);
            frameRt.anchorMax = new Vector2(0f, 0f);
            frameRt.pivot = new Vector2(0f, 0f);
            frameRt.anchoredPosition = new Vector2(32f, 16f);
            frameRt.sizeDelta = new Vector2(240f, 240f);
            _dialoguePortraitFrameImage = frameGo.AddComponent<Image>();
            if (portFrameSprite != null)
            {
                _dialoguePortraitFrameImage.sprite = portFrameSprite;
                _dialoguePortraitFrameImage.type = Image.Type.Sliced;
                _dialoguePortraitFrameImage.color = Color.white;
            }
            else
            {
                _dialoguePortraitFrameImage.color = new Color(0.278f, 0.180f, 0.149f, 1f);
            }
            _dialoguePortraitFrameImage.raycastTarget = false;

            var portGo = new GameObject("Dialogue_Portrait");
            portGo.transform.SetParent(frameGo.transform, false);
            var portRt = portGo.AddComponent<RectTransform>();
            portRt.anchorMin = Vector2.zero;
            portRt.anchorMax = Vector2.one;
            portRt.offsetMin = new Vector2(20f, 20f);
            portRt.offsetMax = new Vector2(-20f, -20f);
            _dialoguePortrait = portGo.AddComponent<Image>();
            _dialoguePortrait.preserveAspect = true;
            _dialoguePortrait.raycastTarget = false;
            var portShadow = portGo.AddComponent<Shadow>();
            portShadow.effectColor = new Color(0.055f, 0.082f, 0.094f, 0.95f);
            portShadow.effectDistance = new Vector2(3f, -3f);

            // Overlapping carved wood speaker nameplate tab
            var tabGo = new GameObject("Dialogue_NameTab");
            tabGo.transform.SetParent(boxGo.transform, false);
            var tabRt = tabGo.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(0f, 1f);
            tabRt.pivot = new Vector2(0f, 0.5f);
            tabRt.anchoredPosition = new Vector2(292f, 16f);
            tabRt.sizeDelta = new Vector2(500f, 48f);
            _dialogueNameTabImage = tabGo.AddComponent<Image>();
            if (woodTabSprite != null)
            {
                _dialogueNameTabImage.sprite = woodTabSprite;
                _dialogueNameTabImage.type = Image.Type.Sliced;
                _dialogueNameTabImage.color = Color.white;
            }
            else
            {
                _dialogueNameTabImage.color = new Color(0.431f, 0.267f, 0.204f, 1f);
            }
            _dialogueNameTabImage.raycastTarget = false;

            var nameGo = new GameObject("Dialogue_Speaker");
            nameGo.transform.SetParent(tabGo.transform, false);
            var nameRt = nameGo.AddComponent<RectTransform>();
            nameRt.anchorMin = Vector2.zero;
            nameRt.anchorMax = Vector2.one;
            nameRt.offsetMin = new Vector2(24f, 0f);
            nameRt.offsetMax = new Vector2(-24f, 0f);
            _dialogueSpeakerText = nameGo.AddComponent<Text>();
            _dialogueSpeakerText.font = fontBold;
            _dialogueSpeakerText.fontSize = 20;
            _dialogueSpeakerText.alignment = TextAnchor.MiddleLeft;
            _dialogueSpeakerText.color = Color.white;
            _dialogueSpeakerText.raycastTarget = false;
            var nameShadow = nameGo.AddComponent<Shadow>();
            nameShadow.effectColor = PixelShadowColor;
            nameShadow.effectDistance = new Vector2(2f, -2f);

            // Top-right line page counter
            var pageGo = new GameObject("Dialogue_PageText");
            pageGo.transform.SetParent(boxGo.transform, false);
            var pageRt = pageGo.AddComponent<RectTransform>();
            pageRt.anchorMin = new Vector2(1f, 1f);
            pageRt.anchorMax = new Vector2(1f, 1f);
            pageRt.pivot = new Vector2(1f, 1f);
            pageRt.anchoredPosition = new Vector2(-40f, -24f);
            pageRt.sizeDelta = new Vector2(140f, 28f);
            _dialoguePageText = pageGo.AddComponent<Text>();
            _dialoguePageText.font = fontReg;
            _dialoguePageText.fontSize = 16;
            _dialoguePageText.alignment = TextAnchor.MiddleRight;
            _dialoguePageText.color = new Color(0.557f, 0.651f, 0.596f, 1f);
            _dialoguePageText.raycastTarget = false;

            // Body Text
            var bodyGo = new GameObject("Dialogue_Body");
            bodyGo.transform.SetParent(boxGo.transform, false);
            var bodyRt = bodyGo.AddComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(296f, 56f);
            bodyRt.offsetMax = new Vector2(-44f, -44f);
            _dialogueBodyText = bodyGo.AddComponent<Text>();
            _dialogueBodyText.font = fontReg;
            _dialogueBodyText.fontSize = 24;
            _dialogueBodyText.lineSpacing = 1.32f;
            _dialogueBodyText.alignment = TextAnchor.UpperLeft;
            _dialogueBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _dialogueBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _dialogueBodyText.color = new Color(0.992f, 0.878f, 0.749f, 1f); // #FDE0BF cream
            _dialogueBodyText.raycastTarget = false;
            var bodyShadow = bodyGo.AddComponent<Shadow>();
            bodyShadow.effectColor = PixelShadowColor;
            bodyShadow.effectDistance = new Vector2(2f, -2f);

            // Bottom-right pixel keycap continue badge
            _dialoguePromptBadge = new GameObject("Dialogue_PromptBadge");
            _dialoguePromptBadge.transform.SetParent(boxGo.transform, false);
            _dialoguePromptBadgeRect = _dialoguePromptBadge.AddComponent<RectTransform>();
            _dialoguePromptBadgeRect.anchorMin = new Vector2(1f, 0f);
            _dialoguePromptBadgeRect.anchorMax = new Vector2(1f, 0f);
            _dialoguePromptBadgeRect.pivot = new Vector2(1f, 0f);
            _dialoguePromptBadgeRect.anchoredPosition = new Vector2(-32f, DialoguePromptBaseY);
            _dialoguePromptBadgeRect.sizeDelta = new Vector2(232f, 40f);
            var badgeImg = _dialoguePromptBadge.AddComponent<Image>();
            if (keycapSprite != null)
            {
                badgeImg.sprite = keycapSprite;
                badgeImg.type = Image.Type.Sliced;
                badgeImg.color = Color.white;
            }
            else
            {
                badgeImg.color = new Color(0.278f, 0.180f, 0.149f, 0.96f);
            }
            badgeImg.raycastTarget = false;

            var promptGo = new GameObject("Dialogue_Prompt");
            promptGo.transform.SetParent(_dialoguePromptBadge.transform, false);
            var promptRt = promptGo.AddComponent<RectTransform>();
            promptRt.anchorMin = Vector2.zero;
            promptRt.anchorMax = Vector2.one;
            promptRt.offsetMin = Vector2.zero;
            promptRt.offsetMax = Vector2.zero;
            _dialoguePromptText = promptGo.AddComponent<Text>();
            _dialoguePromptText.font = fontBold;
            _dialoguePromptText.fontSize = 16;
            _dialoguePromptText.alignment = TextAnchor.MiddleCenter;
            _dialoguePromptText.color = new Color(1f, 0.847f, 0.459f, 1f);
            _dialoguePromptText.text = "▼ SPACE / E";
            _dialoguePromptText.raycastTarget = false;
            var promptShadow = promptGo.AddComponent<Shadow>();
            promptShadow.effectColor = PixelShadowColor;
            promptShadow.effectDistance = new Vector2(2f, -2f);

            _dialogueRoot.SetActive(false);
        }

        public void StartAnimalDialogue(Sprite portrait, string speakerName, Color speakerColor, string[] lines)
        {
            if (_dialogueRoot == null || lines == null || lines.Length == 0) return;

            if (pythonPopupPanel != null) pythonPopupPanel.SetActive(false);
            _dialogueLines = lines;
            _dialogueLineIndex = 0;
            _dialogueCharProgress = 0f;
            _dialogueLastCharCount = -1;
            _dialogueOpenAnimT = 0f;
            _dialogueInputUnlockTime = Time.unscaledTime + 0.20f;
            _preDialogueTimeScale = Time.timeScale > 0.001f ? Time.timeScale : 1f;
            IsDialogueActive = true;
            Time.timeScale = 0f;

            bool isHostile = speakerColor.r > 0.85f && speakerColor.g < 0.55f;
            if (_dialoguePanelImage != null) _dialoguePanelImage.color = isHostile ? HostilePanelTint : Color.white;
            if (_dialogueNameTabImage != null) _dialogueNameTabImage.color = isHostile ? HostileTabTint : Color.white;
            if (_dialoguePortraitFrameImage != null) _dialoguePortraitFrameImage.color = isHostile ? HostileFrameTint : Color.white;

            if (_dialoguePortrait != null)
            {
                _dialoguePortrait.sprite = portrait;
                _dialoguePortrait.enabled = portrait != null;
            }
            if (_dialogueSpeakerText != null)
            {
                _dialogueSpeakerText.text = speakerName;
                _dialogueSpeakerText.color = speakerColor;
            }
            if (_dialoguePageText != null)
            {
                _dialoguePageText.text = $"{_dialogueLineIndex + 1} / {_dialogueLines.Length}";
            }
            if (_dialogueBodyText != null) _dialogueBodyText.text = "";
            if (_dialoguePromptText != null)
            {
                _dialoguePromptText.text = _dialogueLines.Length > 1 ? "▼ SPACE / E" : "▼ TUTUP";
            }
            if (_dialoguePromptBadge != null) _dialoguePromptBadge.SetActive(false);
            if (_dialogueBoxRect != null)
            {
                _dialogueBoxRect.localScale = new Vector3(0.94f, 0.94f, 1f);
                _dialogueBoxRect.anchoredPosition = new Vector2(0f, 18f);
            }

            _dialogueRoot.transform.SetAsLastSibling();
            _dialogueRoot.SetActive(true);
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
        }

        private void UpdateAnimalDialogue(float dt)
        {
            if (_dialogueLines == null || _dialogueLineIndex >= _dialogueLines.Length)
            {
                CloseAnimalDialogue();
                return;
            }

            if (_dialogueOpenAnimT < 1f && _dialogueBoxRect != null)
            {
                _dialogueOpenAnimT = Mathf.Min(1f, _dialogueOpenAnimT + dt / 0.14f);
                float eased = 1f - (1f - _dialogueOpenAnimT) * (1f - _dialogueOpenAnimT);
                float s = Mathf.Lerp(0.94f, 1f, eased);
                _dialogueBoxRect.localScale = new Vector3(s, s, 1f);
                _dialogueBoxRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(18f, DialogueBoxBaseY, eased));
            }

            string fullLine = _dialogueLines[_dialogueLineIndex];
            bool typing = _dialogueCharProgress < fullLine.Length;
            if (typing)
            {
                _dialogueCharProgress = Mathf.Min(fullLine.Length, _dialogueCharProgress + dt * 42f);
                int charCount = Mathf.FloorToInt(_dialogueCharProgress);
                if (charCount != _dialogueLastCharCount)
                {
                    _dialogueLastCharCount = charCount;
                    if (_dialogueBodyText != null)
                    {
                        _dialogueBodyText.text = fullLine.Substring(0, charCount);
                    }
                }
            }

            if (_dialoguePromptBadge != null)
            {
                bool showPrompt = !typing;
                if (_dialoguePromptBadge.activeSelf != showPrompt) _dialoguePromptBadge.SetActive(showPrompt);
                if (showPrompt && _dialoguePromptBadgeRect != null)
                {
                    float bobY = Mathf.Round(Mathf.Sin(Time.unscaledTime * 5.5f) * 2f);
                    _dialoguePromptBadgeRect.anchoredPosition = new Vector2(-32f, DialoguePromptBaseY + bobY);
                }
            }

            if (Time.unscaledTime < _dialogueInputUnlockTime) return;

            bool advancePressed = false;
            if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame
                || Keyboard.current.eKey.wasPressedThisFrame
                || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                advancePressed = true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                advancePressed = true;
            }

            if (!advancePressed) return;

            if (typing)
            {
                _dialogueCharProgress = fullLine.Length;
                _dialogueLastCharCount = fullLine.Length;
                if (_dialogueBodyText != null) _dialogueBodyText.text = fullLine;
            }
            else if (_dialogueLineIndex + 1 < _dialogueLines.Length)
            {
                _dialogueLineIndex++;
                _dialogueCharProgress = 0f;
                _dialogueLastCharCount = -1;
                if (_dialogueBodyText != null) _dialogueBodyText.text = "";
                if (_dialoguePageText != null)
                {
                    _dialoguePageText.text = $"{_dialogueLineIndex + 1} / {_dialogueLines.Length}";
                }
                if (_dialoguePromptText != null)
                {
                    _dialoguePromptText.text = _dialogueLineIndex + 1 < _dialogueLines.Length ? "▼ SPACE / E" : "▼ TUTUP";
                }
                GameJuice.Play(SfxId.UiClick, 0.65f, 0.02f);
            }
            else
            {
                CloseAnimalDialogue();
            }
        }

        private void CloseAnimalDialogue()
        {
            IsDialogueActive = false;
            _dialogueLines = null;
            if (_dialogueRoot != null) _dialogueRoot.SetActive(false);
            Time.timeScale = _preDialogueTimeScale;
            GameJuice.Play(SfxId.UiClick, 0.60f, 0.02f);
            OnDialogueClosed?.Invoke();
        }

        private void ShowSkillUnlockToast(Sprite icon, string title, string subtitle)
        {
            if (_popupIconImage != null && icon != null) _popupIconImage.sprite = icon;
            if (_popupTitleText != null) _popupTitleText.text = title;
            if (_popupSubtitleText != null) _popupSubtitleText.text = subtitle;
            pythonPopupPanel.SetActive(true);
            _popupHideTime = Time.unscaledTime + popupDuration;
        }
    }
}
