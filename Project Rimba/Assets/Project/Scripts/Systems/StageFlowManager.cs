using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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

        [Header("Death Slow-Mo")]
        [SerializeField] private float deathSlowMoScale = 0.18f;
        [SerializeField] private float deathSlowMoDuration = 1.15f;
        [SerializeField] private float deathZoomOrtho = 5.6f;

        private bool _resultShown;
        private bool _deathSequenceRunning;
        private bool _stageCleared;

        private void Awake()
        {
            StyleTracker.ResetRun();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.OnDied += HandlePlayerDied;
            if (goalZone != null) goalZone.OnGoalReached += HandleGoalReached;
            if (retryButton != null) retryButton.onClick.AddListener(RetryStage);
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnDied -= HandlePlayerDied;
            if (goalZone != null) goalZone.OnGoalReached -= HandleGoalReached;
            if (retryButton != null) retryButton.onClick.RemoveListener(RetryStage);
            Time.fixedDeltaTime = 0.02f;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        private void Update()
        {
            if (_resultShown && Keyboard.current != null &&
                (Keyboard.current.rKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                RetryStage();
            }
        }

        private void HandlePlayerDied()
        {
            if (_resultShown || _deathSequenceRunning) return;
            TutorialZone.CloseModalImmediate();
            _deathSequenceRunning = true;
            StartCoroutine(DeathSlowMoRoutine());
        }

        private IEnumerator DeathSlowMoRoutine()
        {
            TutorialZone.ClearOverrideBanner();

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
            if (_resultShown || _deathSequenceRunning) return;
            TutorialZone.CloseModalImmediate();
            _stageCleared = true;
            GameJuice.Play(SfxId.Chime, 0.85f, 0.02f);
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
                        btnText.text = "LANJUT STAGE 1-2";
                    }
                    else
                    {
                        btnText.text = (!_stageCleared && CheckpointTotem.HasActiveCheckpoint) ? "LANJUT CHECKPOINT" : "COBA LAGI";
                    }
                }
            }
            if (resultPanel != null)
            {
                resultPanel.transform.SetAsLastSibling();
                resultPanel.SetActive(true);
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
                GameJuice.Play(SfxId.Chime, 0.65f, 0.04f);
                return;
            }

            if (_stageCleared && !string.IsNullOrEmpty(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
                return;
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
