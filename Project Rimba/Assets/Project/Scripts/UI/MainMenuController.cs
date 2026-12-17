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
