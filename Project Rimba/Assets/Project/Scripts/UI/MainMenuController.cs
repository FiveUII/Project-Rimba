using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProjectRimba.Systems;

namespace ProjectRimba.UI
{
    /// <summary>
    /// Event-driven lobby controller for Jungle Revenge: animated canopy parallax, Stage Select, Controls, and stage launch.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainButtonsRoot;
        [SerializeField] private GameObject stageSelectPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject controlsPanel;

        [Header("Main Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button stageSelectButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button quitButton;

        [Header("Sub-Panel Buttons")]
        [SerializeField] private Button stage1Button;
        [SerializeField] private Button stage2Button;
        [SerializeField] private Button stage3Button;
        [SerializeField] private Button stageBackButton;
        [SerializeField] private Button settingsMusicButton;
        [SerializeField] private Button settingsControlsHudButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button controlsBackButton;

        [Header("Backdrop Motion")]
        [SerializeField] private Transform parallaxRoot;
        [SerializeField] private Animator heroAnimator;
        [SerializeField] private float driftSpeed = 0.65f;

        private float _parallaxOffset;
        private bool _isLoading;
        private Text _settingsMusicText;
        private Text _settingsControlsHudText;

        private struct AmbientParticle
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Vel;
            public float Phase;
            public bool IsEmber;
            public float BaseAlpha;
        }
        private AmbientParticle[] _ambientParticles;
        private RectTransform _particleParent;

        private void Awake()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            CheckpointTotem.ClearCheckpoint();
            StageFlowManager.PendingStageWalkIn = false;
            SyncHeroIdle();

            _settingsMusicText = settingsMusicButton != null ? settingsMusicButton.GetComponentInChildren<Text>(true) : null;
            _settingsControlsHudText = settingsControlsHudButton != null ? settingsControlsHudButton.GetComponentInChildren<Text>(true) : null;
            RefreshSettingsLabels();

            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(true);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            CreateLobbyAmbientParticles();
        }

        private void CreateLobbyAmbientParticles()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            var rootGo = new GameObject("Lobby_AmbientParticles");
            rootGo.transform.SetParent(canvas.transform, false);
            rootGo.transform.SetSiblingIndex(Mathf.Min(1, canvas.transform.childCount - 1));
            _particleParent = rootGo.AddComponent<RectTransform>();
            _particleParent.anchorMin = Vector2.zero;
            _particleParent.anchorMax = Vector2.one;
            _particleParent.offsetMin = Vector2.zero;
            _particleParent.offsetMax = Vector2.zero;

            const int count = 18;
            _ambientParticles = new AmbientParticle[count];
            for (int i = 0; i < count; i++)
            {
                bool isEmber = i >= 9;
                var pGo = new GameObject(isEmber ? $"Ember_{i}" : $"Leaf_{i}");
                pGo.transform.SetParent(_particleParent, false);
                var rt = pGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = isEmber ? new Vector2(8f, 8f) : new Vector2(12f, 8f);
                rt.anchoredPosition = isEmber
                    ? new Vector2(Random.Range(80f, 920f), Random.Range(-520f, 380f))
                    : new Vector2(Random.Range(-920f, -60f), Random.Range(-360f, 520f));

                var img = pGo.AddComponent<Image>();
                img.raycastTarget = false;
                Color col = isEmber
                    ? (i % 2 == 0 ? new Color(1f, 0.62f, 0.20f, 0.85f) : new Color(1f, 0.34f, 0.14f, 0.80f))
                    : (i % 2 == 0 ? new Color(0.45f, 0.78f, 0.38f, 0.80f) : new Color(0.62f, 0.88f, 0.44f, 0.75f));
                img.color = col;

                _ambientParticles[i] = new AmbientParticle
                {
                    Rect = rt,
                    Img = img,
                    IsEmber = isEmber,
                    BaseAlpha = col.a,
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    Vel = isEmber
                        ? new Vector2(Random.Range(-28f, -10f), Random.Range(32f, 68f))
                        : new Vector2(Random.Range(16f, 34f), Random.Range(-42f, -20f))
                };
            }
        }

        private void OnEnable()
        {
            if (startButton != null) startButton.onClick.AddListener(StartAdventure);
            if (stageSelectButton != null) stageSelectButton.onClick.AddListener(OpenStageSelect);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

            if (stage1Button != null) stage1Button.onClick.AddListener(LoadStage1);
            if (stage2Button != null) stage2Button.onClick.AddListener(LoadStage2);
            if (stage3Button != null) stage3Button.onClick.AddListener(LoadStage3);
            if (stageBackButton != null) stageBackButton.onClick.AddListener(ShowMainButtons);
            if (settingsMusicButton != null) settingsMusicButton.onClick.AddListener(ToggleMusicSetting);
            if (settingsControlsHudButton != null) settingsControlsHudButton.onClick.AddListener(ToggleControlsHudSetting);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowMainButtons);
            if (controlsBackButton != null) controlsBackButton.onClick.AddListener(ShowMainButtons);
            BgmManager.OnMusicEnabledChanged += HandleMusicChanged;
        }

        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(StartAdventure);
            if (stageSelectButton != null) stageSelectButton.onClick.RemoveListener(OpenStageSelect);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (controlsButton != null) controlsButton.onClick.RemoveListener(OpenControls);
            if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);

            if (stage1Button != null) stage1Button.onClick.RemoveListener(LoadStage1);
            if (stage2Button != null) stage2Button.onClick.RemoveListener(LoadStage2);
            if (stage3Button != null) stage3Button.onClick.RemoveListener(LoadStage3);
            if (stageBackButton != null) stageBackButton.onClick.RemoveListener(ShowMainButtons);
            if (settingsMusicButton != null) settingsMusicButton.onClick.RemoveListener(ToggleMusicSetting);
            if (settingsControlsHudButton != null) settingsControlsHudButton.onClick.RemoveListener(ToggleControlsHudSetting);
            if (settingsBackButton != null) settingsBackButton.onClick.RemoveListener(ShowMainButtons);
            if (controlsBackButton != null) controlsBackButton.onClick.RemoveListener(ShowMainButtons);
            BgmManager.OnMusicEnabledChanged -= HandleMusicChanged;
        }

        private void Start()
        {
            SyncHeroIdle();
            FocusButton(startButton);
        }

        private void SyncHeroIdle()
        {
            if (heroAnimator == null) return;
            heroAnimator.SetBool("IsGrounded", true);
            heroAnimator.SetFloat("Speed", 0f);
            heroAnimator.SetFloat("VelY", 0f);
        }

        private void Update()
        {
            if (parallaxRoot != null && driftSpeed > 0.001f)
            {
                _parallaxOffset = Mathf.Repeat(_parallaxOffset + driftSpeed * Time.deltaTime, 30f);
                Vector3 pos = parallaxRoot.localPosition;
                parallaxRoot.localPosition = new Vector3(-_parallaxOffset, pos.y, pos.z);
            }

            if (_ambientParticles != null)
            {
                float dt = Time.deltaTime;
                float t = Time.time;
                for (int i = 0; i < _ambientParticles.Length; i++)
                {
                    var p = _ambientParticles[i];
                    if (p.Rect == null) continue;
                    Vector2 pos = p.Rect.anchoredPosition + p.Vel * dt;
                    pos.x += Mathf.Sin(t * 2.2f + p.Phase) * (p.IsEmber ? 10f : 18f) * dt;
                    if (p.IsEmber)
                    {
                        if (pos.y > 560f || pos.x < -120f)
                        {
                            pos = new Vector2(Random.Range(180f, 940f), Random.Range(-560f, -460f));
                        }
                        if (p.Img != null)
                        {
                            Color c = p.Img.color;
                            c.a = p.BaseAlpha * (0.6f + 0.4f * Mathf.Sin(t * 6.5f + p.Phase));
                            p.Img.color = c;
                        }
                    }
                    else
                    {
                        if (pos.y < -560f || pos.x > 160f)
                        {
                            pos = new Vector2(Random.Range(-940f, -180f), Random.Range(480f, 560f));
                        }
                        p.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.8f + p.Phase) * 28f);
                    }
                    p.Rect.anchoredPosition = pos;
                }
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if ((stageSelectPanel != null && stageSelectPanel.activeSelf) ||
                    (settingsPanel != null && settingsPanel.activeSelf) ||
                    (controlsPanel != null && controlsPanel.activeSelf))
                {
                    ShowMainButtons();
                }
            }
        }

        public void StartAdventure() => LoadStage("Stage_1_1");

        private void LoadStage1() => LoadStage("Stage_1_1");
        private void LoadStage2() => LoadStage("Stage_1_2");
        private void LoadStage3() => LoadStage("Stage_1_3_Boss");

        public void LoadStage(string sceneName)
        {
            if (_isLoading || string.IsNullOrEmpty(sceneName)) return;
            _isLoading = true;
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            CheckpointTotem.ClearCheckpoint();
            StageFlowManager.PendingStageWalkIn = true;
            SceneManager.LoadScene(sceneName);
        }

        public void OpenStageSelect()
        {
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(true);
            FocusButton(stage1Button);
        }

        public void OpenSettings()
        {
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            RefreshSettingsLabels();
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            FocusButton(settingsMusicButton);
        }

        public void OpenControls()
        {
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(true);
            FocusButton(controlsBackButton);
        }

        public void ShowMainButtons()
        {
            GameJuice.Play(SfxId.UiBack, 0.68f, 0.02f);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(true);
            FocusButton(startButton);
        }

        public void ToggleMusicSetting()
        {
            BgmManager.ToggleMusic();
            RefreshSettingsLabels();
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
        }

        public void ToggleControlsHudSetting()
        {
            bool next = !(PlayerPrefs.GetInt(StageFlowManager.ShowControlsPrefKey, 1) == 1);
            PlayerPrefs.SetInt(StageFlowManager.ShowControlsPrefKey, next ? 1 : 0);
            PlayerPrefs.Save();
            RefreshSettingsLabels();
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
        }

        private void HandleMusicChanged(bool _)
        {
            RefreshSettingsLabels();
        }

        private void RefreshSettingsLabels()
        {
            bool musicOn = BgmManager.IsMusicEnabled;
            bool controlsOn = PlayerPrefs.GetInt(StageFlowManager.ShowControlsPrefKey, 1) == 1;
            if (_settingsMusicText != null) _settingsMusicText.text = musicOn ? "MUSIK: ON" : "MUSIK: OFF";
            if (_settingsControlsHudText != null) _settingsControlsHudText.text = controlsOn ? "INFO KONTROL: ON" : "INFO KONTROL: OFF";
        }

        public void QuitGame()
        {
            GameJuice.Play(SfxId.UiBack, 0.68f, 0.02f);
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private static void FocusButton(Button btn)
        {
            if (btn != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(btn.gameObject);
            }
        }
    }
}
