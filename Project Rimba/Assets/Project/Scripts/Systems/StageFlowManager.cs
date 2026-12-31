using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProjectRimba.Enemy;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    public class StageFlowManager : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private GoalZone goalZone;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Button retryButton;
        [SerializeField] private string nextSceneName = "";
        [SerializeField] private string nextButtonLabel = "";

        [Header("Pause Menu")]
        [SerializeField] private Button menuButton;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseLobbyButton;
        [SerializeField] private GameObject controlsHudStrip;
        [SerializeField] private Button pauseToggleControlsButton;
        [SerializeField] private Button pauseToggleMusicButton;

        public const string ShowControlsPrefKey = "ProjectRimba_ShowControlsHud";
        public static bool PendingStageWalkIn { get; set; }
        public static bool IsPaused { get; private set; }
        private static int _lastResumeFrame = -10;
        public static bool IsPauseBlockingInput => IsPaused || Time.frameCount <= _lastResumeFrame + 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PendingStageWalkIn = false;
            IsPaused = false;
            _lastResumeFrame = -10;
        }

        [Header("Death Slow-Mo")]
        [SerializeField] private float deathSlowMoScale = 0.18f;
        [SerializeField] private float deathSlowMoDuration = 1.15f;
        [SerializeField] private float deathZoomOrtho = 5.6f;

        private bool _resultShown;
        private bool _deathSequenceRunning;
        private bool _stageCleared;
        private bool _transitionSequenceRunning;
        private Text _pauseToggleControlsText;
        private Text _pauseToggleMusicText;
        private Text _pauseDifficultyText;
        private GameObject _rankStampRoot;
        private Image _rankStampBg;
        private Text _rankStampLetter;
        private Coroutine _rankStampRoutine;

        private void Awake()
        {
            IsPaused = false;
            _lastResumeFrame = -10;
            CheckpointTotem.ClearCheckpoint();
            StyleTracker.ResetRun();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
            _pauseToggleControlsText = pauseToggleControlsButton != null
                ? pauseToggleControlsButton.GetComponentInChildren<Text>(true)
                : null;
            _pauseToggleMusicText = pauseToggleMusicButton != null
                ? pauseToggleMusicButton.GetComponentInChildren<Text>(true)
                : null;
            ApplyControlsHudVisibility(PlayerPrefs.GetInt(ShowControlsPrefKey, 1) == 1);
            UpdateMusicButtonLabel(BgmManager.IsMusicEnabled);
        }

        private void Start()
        {
            if (PendingStageWalkIn)
            {
                PendingStageWalkIn = false;
                StartCoroutine(WalkInEntranceRoutine());
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.OnDied += HandlePlayerDied;
            if (goalZone != null) goalZone.OnGoalReached += HandleGoalReached;
            if (retryButton != null) retryButton.onClick.AddListener(RetryStage);
            if (menuButton != null) menuButton.onClick.AddListener(TogglePause);
            if (pauseResumeButton != null) pauseResumeButton.onClick.AddListener(ResumeGame);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(RestartStageFromStart);
            if (pauseLobbyButton != null) pauseLobbyButton.onClick.AddListener(ReturnToLobby);
            if (pauseToggleControlsButton != null) pauseToggleControlsButton.onClick.AddListener(ToggleControlsHud);
            if (pauseToggleMusicButton != null) pauseToggleMusicButton.onClick.AddListener(ToggleMusic);
            BgmManager.OnMusicEnabledChanged += UpdateMusicButtonLabel;
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnDied -= HandlePlayerDied;
            if (goalZone != null) goalZone.OnGoalReached -= HandleGoalReached;
            if (retryButton != null) retryButton.onClick.RemoveListener(RetryStage);
            if (menuButton != null) menuButton.onClick.RemoveListener(TogglePause);
            if (pauseResumeButton != null) pauseResumeButton.onClick.RemoveListener(ResumeGame);
            if (pauseRestartButton != null) pauseRestartButton.onClick.RemoveListener(RestartStageFromStart);
            if (pauseLobbyButton != null) pauseLobbyButton.onClick.RemoveListener(ReturnToLobby);
            if (pauseToggleControlsButton != null) pauseToggleControlsButton.onClick.RemoveListener(ToggleControlsHud);
            if (pauseToggleMusicButton != null) pauseToggleMusicButton.onClick.RemoveListener(ToggleMusic);
            BgmManager.OnMusicEnabledChanged -= UpdateMusicButtonLabel;
            Time.fixedDeltaTime = 0.02f;
        }

        private void OnDestroy()
        {
            IsPaused = false;
            StyleTracker.SetPaused(false);
            _lastResumeFrame = -10;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        private void Update()
        {
            if (_resultShown && Keyboard.current != null &&
                (Keyboard.current.rKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                RetryStage();
                return;
            }

            if (!_resultShown && !_deathSequenceRunning && !_transitionSequenceRunning
                && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
                && !TutorialZone.IsModalBlockingInput
                && !ProjectRimba.UI.HudController.IsDialogueActive
                && !ProjectRimba.UI.CutscenePlayer.IsPlaying)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        public void PauseGame()
        {
            if (IsPaused || _resultShown || _deathSequenceRunning || _transitionSequenceRunning || TutorialZone.IsModalBlockingInput || ProjectRimba.UI.HudController.IsDialogueActive || ProjectRimba.UI.CutscenePlayer.IsPlaying)
            {
                return;
            }

            IsPaused = true;
            StyleTracker.SetPaused(true);
            Time.timeScale = 0f;
            Time.fixedDeltaTime = 0.02f;

            if (pausePanel != null)
            {
                EnsurePauseDifficultyLabel();
                if (_pauseDifficultyText != null)
                {
                    _pauseDifficultyText.text = $"KESULITAN: {GameDifficulty.DisplayName}";
                    _pauseDifficultyText.color = GameDifficulty.BadgeColor;
                }
                pausePanel.transform.SetAsLastSibling();
                pausePanel.SetActive(true);
            }
            ApplyControlsHudVisibility(PlayerPrefs.GetInt(ShowControlsPrefKey, 1) == 1);
            UpdateMusicButtonLabel(BgmManager.IsMusicEnabled);
            if (pauseResumeButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(pauseResumeButton.gameObject);
            }
            GameJuice.Play(SfxId.UiClick, 0.65f, 0.02f);
        }

        private void EnsurePauseDifficultyLabel()
        {
            if (_pauseDifficultyText != null || pausePanel == null) return;
            Font fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Transform boxParent = pauseLobbyButton != null && pauseLobbyButton.transform.parent != null
                ? pauseLobbyButton.transform.parent
                : pausePanel.transform;
            var go = new GameObject("Pause_DifficultyBadge");
            go.transform.SetParent(boxParent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 26f);
            rt.sizeDelta = new Vector2(360f, 32f);
            _pauseDifficultyText = go.AddComponent<Text>();
            _pauseDifficultyText.font = fontBold;
            _pauseDifficultyText.fontSize = 18;
            _pauseDifficultyText.alignment = TextAnchor.MiddleCenter;
            _pauseDifficultyText.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(2f, -2f);
        }

        public void ResumeGame()
        {
            if (!IsPaused) return;

            IsPaused = false;
            StyleTracker.SetPaused(false);
            _lastResumeFrame = Time.frameCount;
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
            float targetScale = EnemyIntroTutorial.IsSlowMoActive ? EnemyIntroTutorial.ActiveSlowMoScale : 1f;
            Time.timeScale = targetScale;
            Time.fixedDeltaTime = 0.02f * targetScale;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void RestartStageFromStart()
        {
            IsPaused = false;
            StyleTracker.SetPaused(false);
            _lastResumeFrame = Time.frameCount;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            PendingStageWalkIn = false;
            CheckpointTotem.ClearCheckpoint();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToLobby()
        {
            IsPaused = false;
            StyleTracker.SetPaused(false);
            _lastResumeFrame = Time.frameCount;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            PendingStageWalkIn = false;
            CheckpointTotem.ClearCheckpoint();
            SceneManager.LoadScene("MainMenu");
        }

        public void ToggleMusic()
        {
            bool enabled = BgmManager.ToggleMusic();
            UpdateMusicButtonLabel(enabled);
            GameJuice.Play(SfxId.UiClick, 0.65f, 0.02f);
        }

        private void UpdateMusicButtonLabel(bool enabled)
        {
            if (_pauseToggleMusicText != null)
            {
                _pauseToggleMusicText.text = enabled ? "MUSIK: ON" : "MUSIK: OFF";
            }
        }

        public void ToggleControlsHud()
        {
            bool next = !(PlayerPrefs.GetInt(ShowControlsPrefKey, 1) == 1);
            PlayerPrefs.SetInt(ShowControlsPrefKey, next ? 1 : 0);
            PlayerPrefs.Save();
            ApplyControlsHudVisibility(next);
            GameJuice.Play(SfxId.UiClick, 0.65f, 0.02f);
        }

        private void ApplyControlsHudVisibility(bool visible)
        {
            if (controlsHudStrip != null) controlsHudStrip.SetActive(visible);
            if (_pauseToggleControlsText != null)
            {
                _pauseToggleControlsText.text = visible ? "INFO KONTROL: ON" : "INFO KONTROL: OFF";
            }
        }

        private void ClearPauseForStateTransition()
        {
            if (!IsPaused) return;
            IsPaused = false;
            StyleTracker.SetPaused(false);
            _lastResumeFrame = Time.frameCount;
            if (pausePanel != null) pausePanel.SetActive(false);
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        private void HandlePlayerDied()
        {
            if (_resultShown || _deathSequenceRunning || _transitionSequenceRunning || _stageCleared) return;
            StyleTracker.RecordDeath();
            ClearPauseForStateTransition();
            TutorialZone.CloseModalImmediate();
            _deathSequenceRunning = true;
            StartCoroutine(DeathSlowMoRoutine());
        }

        private IEnumerator DeathSlowMoRoutine()
        {
            TutorialZone.ClearOverrideBanner();
            BgmManager.PlayDefeatTheme();

            if (playerHealth != null && playerHealth.TryGetComponent(out OrangutanController ctrl))
            {
                ctrl.SetDeadState();
            }

            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.35f, 0.25f);
                if (playerHealth != null)
                {
                    camFollow.SetSpotlightFocus(playerHealth.transform.position, deathZoomOrtho, 0.85f);
                }
            }

            Time.timeScale = deathSlowMoScale;
            Time.fixedDeltaTime = 0.02f * deathSlowMoScale;

            yield return new WaitForSecondsRealtime(deathSlowMoDuration);

            ShowResult("ORANG UTAN LUMPUH");
        }

        private void HandleGoalReached()
        {
            if (_resultShown || _deathSequenceRunning || _transitionSequenceRunning) return;
            ClearPauseForStateTransition();
            StartCoroutine(WalkOutAndShowClearRoutine());
        }

        public void TriggerBossVictory()
        {
            if (_resultShown || _deathSequenceRunning || _transitionSequenceRunning) return;
            ClearPauseForStateTransition();
            _transitionSequenceRunning = true;
            _stageCleared = true;
            if (playerHealth != null)
            {
                playerHealth.ExtinguishBurn();
                playerHealth.GrantBriefInvincibility(10f);
            }
            TutorialZone.CloseModalImmediate();
            GameJuice.Play(SfxId.UiStageClear, 0.88f, 0.0f);
            ProjectRimba.UI.CutscenePlayer.PlayEndingCutscene(() =>
            {
                int curHp = playerHealth != null ? playerHealth.CurrentSegments : 5;
                int maxHp = playerHealth != null ? playerHealth.MaxSegments : 5;
                ShowResult("RIMBA TEKKA SELAMAT!\n" + StyleTracker.BuildStageClearSummary(curHp, maxHp));
            });
        }

        private IEnumerator WalkInEntranceRoutine()
        {
            if (playerHealth == null || !playerHealth.TryGetComponent(out OrangutanController ctrl)) yield break;

            var leftBnd = GameObject.Find("WorldBoundary_Left")?.GetComponent<Collider2D>();
            bool hadLeftBnd = leftBnd != null && leftBnd.enabled;
            if (leftBnd != null) leftBnd.enabled = false;

            float targetX = ctrl.transform.position.x;
            float y = ctrl.transform.position.y;
            Vector3 entryPos = new Vector3(-3.0f, y, 0f);
            ctrl.transform.position = entryPos;
            if (ctrl.TryGetComponent(out Rigidbody2D rb))
            {
                rb.position = entryPos;
                rb.linearVelocity = Vector2.zero;
            }

            yield return null;
            ctrl.StartAutoWalk(1f, 6.2f);
            float elapsed = 0f;
            while (ctrl.transform.position.x < targetX && elapsed < 2.5f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            ctrl.StopAutoWalk();
            if (hadLeftBnd) leftBnd.enabled = true;
        }

        private IEnumerator WalkOutAndShowClearRoutine()
        {
            _transitionSequenceRunning = true;
            TutorialZone.CloseModalImmediate();
            _stageCleared = true;
            if (playerHealth != null)
            {
                playerHealth.ExtinguishBurn();
                playerHealth.GrantBriefInvincibility(10f);
            }
            GameJuice.Play(SfxId.UiStageClear, 0.88f, 0.0f);
            BgmManager.PlayStageClearTheme();

            if (playerHealth != null && playerHealth.TryGetComponent(out OrangutanController ctrl))
            {
                var rightBnd = GameObject.Find("WorldBoundary_Right")?.GetComponent<Collider2D>();
                if (rightBnd != null) rightBnd.enabled = false;

                float exitX = (Camera.main != null
                    ? Camera.main.transform.position.x + Camera.main.orthographicSize * Camera.main.aspect
                    : ctrl.transform.position.x + 12f) + 2.5f;

                ctrl.StartAutoWalk(1f, 6.5f);
                float elapsed = 0f;
                while (ctrl.transform.position.x < exitX && elapsed < 2.5f)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                ctrl.StopAutoWalk();
            }

            int curHp = playerHealth != null ? playerHealth.CurrentSegments : 5;
            int maxHp = playerHealth != null ? playerHealth.MaxSegments : 5;
            ShowResult(StyleTracker.BuildStageClearSummary(curHp, maxHp));
        }

        private void ShowResult(string title)
        {
            _resultShown = true;
            if (resultTitleText != null) resultTitleText.text = title;
            if (retryButton != null)
            {
                var btnText = retryButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    if (_stageCleared && !string.IsNullOrEmpty(nextSceneName))
                    {
                        btnText.text = !string.IsNullOrEmpty(nextButtonLabel) ? nextButtonLabel : "NEXT STAGE";
                    }
                    else
                    {
                        btnText.text = (!_stageCleared && CheckpointTotem.HasActiveCheckpoint) ? "LANJUT CHECKPOINT" : "COBA LAGI";
                    }
                }
            }
            if (resultPanel != null)
            {
                EnsureRankStampUi();
                resultPanel.transform.SetAsLastSibling();
                resultPanel.SetActive(true);
            }
            if (_rankStampRoot != null)
            {
                int curHp = playerHealth != null ? playerHealth.CurrentSegments : 5;
                int maxHp = playerHealth != null ? playerHealth.MaxSegments : 5;
                StageRankResult res = StyleTracker.EvaluateStageResult(SceneManager.GetActiveScene().name, curHp, maxHp);
                if (_stageCleared && !res.SkipRank)
                {
                    _rankStampRoot.SetActive(true);
                    Color tierCol = StyleTracker.GetRankColor(res.Rank);
                    if (_rankStampLetter != null)
                    {
                        _rankStampLetter.text = res.Rank;
                        _rankStampLetter.color = tierCol;
                    }
                    if (_rankStampBg != null)
                    {
                        _rankStampBg.color = Color.Lerp(new Color(0.24f, 0.18f, 0.12f, 0.96f), tierCol, 0.25f);
                    }
                    if (_rankStampRoutine != null) StopCoroutine(_rankStampRoutine);
                    _rankStampRoutine = StartCoroutine(AnimateRankStampRoutine(res.Rank));
                }
                else
                {
                    _rankStampRoot.SetActive(false);
                }
            }
            if (retryButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
            }
            Time.timeScale = 0f;
            Time.fixedDeltaTime = 0.02f;
        }

        public void RetryStage()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.ClearSpotlightFocus();
            }

            if (!_stageCleared && CheckpointTotem.HasActiveCheckpoint && playerHealth != null)
            {
                _resultShown = false;
                _deathSequenceRunning = false;
                if (resultPanel != null) resultPanel.SetActive(false);

                playerHealth.ReviveFull();
                if (playerHealth.TryGetComponent(out OrangutanController ctrl))
                {
                    ctrl.ReviveAt(CheckpointTotem.ActiveCheckpointPos);
                }
                SummitAmbushArena.ResetEntryBarricadeIfNotCleared();
                ArsonistBoss.ResetActiveEncounterIfNotDefeated();
                BgmManager.RestoreCurrentSceneTheme();
                GameJuice.Play(SfxId.EnvCheckpoint, 0.78f, 0.0f);
                return;
            }

            if (_stageCleared && !string.IsNullOrEmpty(nextSceneName))
            {
                string targetScene = nextSceneName;
                _resultShown = false;
                if (resultPanel != null) resultPanel.SetActive(false);
                if (targetScene == "Stage_1_2")
                {
                    ProjectRimba.UI.CutscenePlayer.PlayStage1To2Cutscene(() => LoadClearedNextScene(targetScene));
                    return;
                }
                if (targetScene == "Stage_1_3_Boss")
                {
                    ProjectRimba.UI.CutscenePlayer.PlayStage2To3Cutscene(() => LoadClearedNextScene(targetScene));
                    return;
                }
                LoadClearedNextScene(targetScene);
                return;
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void EnsureRankStampUi()
        {
            if (_rankStampRoot != null || resultPanel == null) return;
            Font fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite frameSprite = Resources.Load<Sprite>("UI/ui_portrait_frame") ?? Resources.Load<Sprite>("UI/ui_panel_plaque");

            _rankStampRoot = new GameObject("ResultRank_Stamp");
            _rankStampRoot.transform.SetParent(resultPanel.transform, false);
            var rt = _rankStampRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -20f);
            rt.sizeDelta = new Vector2(112f, 112f);

            _rankStampBg = _rankStampRoot.AddComponent<Image>();
            if (frameSprite != null)
            {
                _rankStampBg.sprite = frameSprite;
                _rankStampBg.type = Image.Type.Sliced;
            }
            _rankStampBg.color = new Color(0.24f, 0.18f, 0.12f, 0.96f);
            _rankStampBg.raycastTarget = false;

            var subGo = new GameObject("Rank_Sub");
            subGo.transform.SetParent(_rankStampRoot.transform, false);
            var subRt = subGo.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -10f);
            subRt.sizeDelta = new Vector2(96f, 20f);
            var subTxt = subGo.AddComponent<Text>();
            subTxt.font = fontBold;
            subTxt.fontSize = 14;
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.color = new Color(0.88f, 0.82f, 0.68f, 0.95f);
            subTxt.text = "RANK";
            subTxt.raycastTarget = false;

            var letterGo = new GameObject("Rank_Letter");
            letterGo.transform.SetParent(_rankStampRoot.transform, false);
            var lRt = letterGo.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.5f, 0.5f);
            lRt.anchorMax = new Vector2(0.5f, 0.5f);
            lRt.pivot = new Vector2(0.5f, 0.5f);
            lRt.anchoredPosition = new Vector2(0f, -10f);
            lRt.sizeDelta = new Vector2(96f, 76f);
            _rankStampLetter = letterGo.AddComponent<Text>();
            _rankStampLetter.font = fontBold;
            _rankStampLetter.fontSize = 62;
            _rankStampLetter.alignment = TextAnchor.MiddleCenter;
            _rankStampLetter.color = Color.white;
            _rankStampLetter.raycastTarget = false;
            var sh = letterGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(3f, -3f);
            _rankStampRoot.SetActive(false);
        }

        private IEnumerator AnimateRankStampRoutine(string rank)
        {
            if (_rankStampRoot == null) yield break;
            float elapsed = 0f;
            const float slamDur = 0.24f;
            while (elapsed < slamDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / slamDur);
                float ease = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(2.5f, 1.0f, ease);
                _rankStampRoot.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            _rankStampRoot.transform.localScale = Vector3.one;
            GameJuice.Play(SfxId.EnvWoodBreak, 0.50f, 0.04f);

            if (rank == "S")
            {
                while (_rankStampRoot != null && _rankStampRoot.activeInHierarchy)
                {
                    float pulse = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f);
                    _rankStampRoot.transform.localScale = new Vector3(pulse, pulse, 1f);
                    yield return null;
                }
            }
            _rankStampRoutine = null;
        }

        private void LoadClearedNextScene(string targetScene)
        {
            PendingStageWalkIn = targetScene != "MainMenu";
            CheckpointTotem.ClearCheckpoint();
            SceneManager.LoadScene(targetScene);
        }
    }
}
