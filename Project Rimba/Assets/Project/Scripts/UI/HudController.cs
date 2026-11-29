using UnityEngine;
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

        [Header("Low HP Danger Vignette")]
        [SerializeField] private Image lowHpVignetteImage;
        [SerializeField] private Color lowHpGlowColor = new Color(0.9f, 0.08f, 0.08f, 1f);
        [SerializeField] private float lowHpPulseSpeed = 5.8f;
        [SerializeField] private float lowHpMinAlpha = 0.24f;
        [SerializeField] private float lowHpMaxAlpha = 0.68f;

        private static readonly Color PortraitHurtFlash = new Color(0.90f, 0.30f, 0.30f, 1f);
        private static readonly Color PixelShadowColor = new Color(0.10f, 0.15f, 0.17f, 0.95f);

        private bool _hasShownPopup;
        private float _popupHideTime;
        private bool _isCriticalHp;
        private float _vignetteAlpha;
        private Texture2D _runtimeVignetteTex;
        private Sprite _runtimeVignetteSprite;
        private Text _stylePopupText;
        private float _stylePopupTimer;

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

            _leafPulseTimers = new float[leafIcons != null ? leafIcons.Length : 0];
            if (lowHpVignetteImage == null)
            {
                CreateRuntimeLowHpVignette();
            }
            CreateStylePopupText();
        }

        private void OnDestroy()
        {
            if (_runtimeVignetteSprite != null) Destroy(_runtimeVignetteSprite);
            if (_runtimeVignetteTex != null) Destroy(_runtimeVignetteTex);
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.OnHealthChanged += UpdateHealth;
            if (playerAdrenaline != null)
            {
                playerAdrenaline.OnAdrenalineChanged += UpdateAdrenaline;
                playerAdrenaline.OnHealProgress += UpdateHealProgress;
            }
            if (playerController != null)
            {
                playerController.OnPythonUnlockedChanged += UpdatePythonSkill;
            }
            StyleTracker.OnStylePopup += ShowStylePopup;
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                UpdateHealth(playerHealth.CurrentSegments, playerHealth.MaxSegments);
            }
            if (playerAdrenaline != null)
            {
                UpdateAdrenaline(playerAdrenaline.CurrentAdrenaline, playerAdrenaline.MaxAdrenaline);
                UpdateHealProgress(0f);
            }
            if (playerController != null)
            {
                UpdatePythonSkill(playerController.HasPythonSkill);
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHealth;
            }

            if (playerAdrenaline != null)
            {
                playerAdrenaline.OnAdrenalineChanged -= UpdateAdrenaline;
                playerAdrenaline.OnHealProgress -= UpdateHealProgress;
            }
            if (playerController != null)
            {
                playerController.OnPythonUnlockedChanged -= UpdatePythonSkill;
            }
            StyleTracker.OnStylePopup -= ShowStylePopup;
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

        private void RefreshHealReadyBadge()
        {
            if (healReadyBadge == null) return;
            bool ready = _lastAdrenaline >= 50f && _lastHp > 0 && _lastHp < _lastMaxHp;
            if (healReadyBadge.activeSelf != ready)
            {
                healReadyBadge.SetActive(ready);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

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
                    portraitImage.color = Color.Lerp(Color.white, PortraitHurtFlash, _portraitFlashTimer / 0.18f);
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

            if (lowHpVignetteImage != null)
            {
                if (_isCriticalHp)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * lowHpPulseSpeed);
                    _vignetteAlpha = Mathf.Lerp(lowHpMinAlpha, lowHpMaxAlpha, pulse);
                }
                else
                {
                    _vignetteAlpha = Mathf.MoveTowards(_vignetteAlpha, 0f, dt * 3.5f);
                }

                lowHpVignetteImage.enabled = _vignetteAlpha > 0.005f;
                if (lowHpVignetteImage.enabled)
                {
                    lowHpVignetteImage.color = new Color(lowHpGlowColor.r, lowHpGlowColor.g, lowHpGlowColor.b, _vignetteAlpha);
                }
            }

            if (_stylePopupText != null && _stylePopupTimer > 0f)
            {
                _stylePopupTimer -= dt;
                float norm = Mathf.Clamp01(_stylePopupTimer / 1.35f);
                float alpha = Mathf.Clamp01(norm * 2.2f);
                Color c = _stylePopupText.color;
                c.a = alpha;
                _stylePopupText.color = c;
                _stylePopupText.transform.localScale = Vector3.Lerp(_stylePopupText.transform.localScale, Vector3.one, Mathf.Clamp01(14f * dt));
                if (_stylePopupTimer <= 0f) _stylePopupText.enabled = false;
            }
        }

        private void ShowStylePopup(string label, int points)
        {
            if (_stylePopupText == null) return;
            _stylePopupText.text = $"{label}  +{points}";
            _stylePopupText.color = new Color(1f, 0.85f, 0.46f, 1f);
            _stylePopupText.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            _stylePopupText.enabled = true;
            _stylePopupTimer = 1.35f;
        }

        private void CreateStylePopupText()
        {
            var go = new GameObject("StylePopup_Text");
            go.transform.SetParent(transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-32f, -28f);
            rect.sizeDelta = new Vector2(520f, 40f);

            _stylePopupText = go.AddComponent<Text>();
            _stylePopupText.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _stylePopupText.fontSize = 24;
            _stylePopupText.fontStyle = FontStyle.Normal;
            _stylePopupText.alignment = TextAnchor.MiddleRight;
            _stylePopupText.color = new Color(1f, 0.85f, 0.46f, 1f);
            _stylePopupText.raycastTarget = false;
            _stylePopupText.enabled = false;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = PixelShadowColor;
            shadow.effectDistance = new Vector2(2f, -2f);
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
            if (unlocked && !_hasShownPopup && pythonPopupPanel != null)
            {
                _hasShownPopup = true;
                pythonPopupPanel.SetActive(true);
                _popupHideTime = Time.unscaledTime + popupDuration;
            }
        }
    }
}
