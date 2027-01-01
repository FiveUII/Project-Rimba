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
        [SerializeField] private Button stageTutorialButton;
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
        private Text _settingsSfxText;
        private Text _settingsControlsHudText;
        private Text _settingsDifficultyText;
        private Button _scoreHistoryButton;
        private GameObject _scoreHistoryModalRoot;
        private readonly Button[] _historyStageButtons = new Button[3];
        private readonly Button[] _historyDiffButtons = new Button[3];
        private readonly Image[] _historyStageImages = new Image[3];
        private readonly Image[] _historyDiffImages = new Image[3];
        private Text _historySubtitleText;
        private Text _historyBodyText;
        private int _selectedHistoryStageIdx;
        private int _selectedHistoryDiffIdx = 1;
        private GameObject _difficultyModalRoot;
        private readonly Button[] _difficultyButtons = new Button[3];
        private string _pendingDifficultyScene = "Stage_0_Tutorial";
        private bool _pendingPlayOpeningCutscene = true;
        private bool _difficultyOpenedFromStageSelect;

        private static readonly string[] HistoryStageLabels = { "1-1", "1-2", "1-3" };
        private static readonly string[] HistoryStageTitles = { "1-1  KANOPI TERKOYAK", "1-2  GAMBUT MEMBARA", "1-3  BOSS FIGHT" };
        private static readonly string[] HistoryStageScenes = { "Stage_1_1", "Stage_1_2", "Stage_1_3_Boss" };
        private static readonly string[] HistoryDiffKeys = { "SANTAI", "NORMAL", "GANAS" };

        private struct AmbientParticle
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Vel;
            public float Phase;
            public byte Kind; // 0 = leaf, 1 = ember, 2 = smoke
            public float BaseAlpha;
        }
        private AmbientParticle[] _ambientParticles;
        private RectTransform _particleParent;
        private Image _lobbyFireGlow;
        private static Sprite _smokePuffSprite;

        private static Sprite GetOrCreateSmokeSprite()
        {
            if (_smokePuffSprite != null) return _smokePuffSprite;
            const int sz = 16;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Vector2 center = new Vector2(7.5f, 7.5f);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / 7.5f;
                    float a = d >= 1f ? 0f : (d > 0.72f ? 0.35f : (d > 0.42f ? 0.72f : 1f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _smokePuffSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 16f);
            return _smokePuffSprite;
        }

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
            if (stage3Button != null)
            {
                var s3Txt = stage3Button.GetComponentInChildren<Text>(true);
                if (s3Txt != null) s3Txt.text = "1-3  BOSS FIGHT";
            }

            CreateSettingsSfxButton();
            CreateSettingsDifficultyButton();
            CreateLobbyScoreHistoryButton();
            CreateScoreHistoryModal();
            CreateDifficultyModal();
            RefreshSettingsLabels();

            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(true);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
            if (_difficultyModalRoot != null) _difficultyModalRoot.SetActive(false);
            CreateLobbyAmbientParticles();
        }

        private void CreateSettingsSfxButton()
        {
            if (settingsPanel == null || settingsMusicButton == null) return;
            var cloneGo = Instantiate(settingsMusicButton.gameObject, settingsMusicButton.transform.parent);
            cloneGo.name = "Settings_SfxVolumeButton";
            var btn = cloneGo.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(CycleSfxSetting);
            }
            _settingsSfxText = cloneGo.GetComponentInChildren<Text>(true);
            var layout = settingsMusicButton.transform.parent.GetComponent<LayoutGroup>();
            if (layout != null)
            {
                cloneGo.transform.SetSiblingIndex(settingsMusicButton.transform.GetSiblingIndex() + 1);
            }
        }

        private void CreateLobbyScoreHistoryButton()
        {
            if (mainButtonsRoot == null || stageSelectButton == null) return;
            var cloneGo = Instantiate(stageSelectButton.gameObject, mainButtonsRoot.transform);
            cloneGo.name = "Btn_ScoreHistory";
            _scoreHistoryButton = cloneGo.GetComponent<Button>();
            if (_scoreHistoryButton != null)
            {
                _scoreHistoryButton.onClick.RemoveAllListeners();
                _scoreHistoryButton.onClick.AddListener(OpenScoreHistory);
            }
            var lbl = cloneGo.GetComponentInChildren<Text>(true);
            if (lbl != null) lbl.text = "RIWAYAT SKOR";

            Button[] ordered =
            {
                startButton,
                stageSelectButton,
                _scoreHistoryButton,
                settingsButton,
                controlsButton,
                quitButton
            };
            RectTransform startRt = startButton != null ? startButton.GetComponent<RectTransform>() : null;
            float xPos = startRt != null ? startRt.anchoredPosition.x : 340f;
            for (int i = 0; i < ordered.Length; i++)
            {
                if (ordered[i] == null) continue;
                var rt = ordered[i].GetComponent<RectTransform>();
                if (rt == null) continue;
                rt.sizeDelta = new Vector2(430f, 54f);
                rt.anchoredPosition = new Vector2(xPos, 66f - i * 64f);
            }
        }

        private void CreateScoreHistoryModal()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            Font fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font fontReg = Resources.Load<Font>("UI/Silkscreen-Regular") ?? fontBold;
            Sprite modalSprite = Resources.Load<Sprite>("UI/ui_panel_modal");
            Sprite woodBtnSprite = Resources.Load<Sprite>("UI/ui_button_wood");
            Sprite plaqueSprite = Resources.Load<Sprite>("UI/ui_panel_plaque");

            _scoreHistoryModalRoot = new GameObject("ScoreHistory_Modal");
            _scoreHistoryModalRoot.transform.SetParent(canvas.transform, false);
            var rootRt = _scoreHistoryModalRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            var scrim = _scoreHistoryModalRoot.AddComponent<Image>();
            scrim.color = new Color(0.05f, 0.04f, 0.03f, 0.72f);

            var panelGo = new GameObject("Modal_Panel");
            panelGo.transform.SetParent(_scoreHistoryModalRoot.transform, false);
            var pRt = panelGo.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.pivot = new Vector2(0.5f, 0.5f);
            pRt.sizeDelta = new Vector2(720f, 520f);
            var pImg = panelGo.AddComponent<Image>();
            if (modalSprite != null)
            {
                pImg.sprite = modalSprite;
                pImg.type = Image.Type.Sliced;
            }
            pImg.color = new Color(0.95f, 0.90f, 0.80f, 1f);

            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(panelGo.transform, false);
            var tRt = titleGo.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -24f);
            tRt.sizeDelta = new Vector2(620f, 44f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = fontBold;
            titleTxt.fontSize = 28;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(1f, 0.89f, 0.59f, 1f);
            titleTxt.text = "RIWAYAT SKOR";
            titleTxt.raycastTarget = false;
            var tSh = titleGo.AddComponent<Shadow>();
            tSh.effectColor = new Color(0f, 0f, 0f, 0.8f);
            tSh.effectDistance = new Vector2(2f, -2f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btnGo = new GameObject($"Tab_Stage_{HistoryStageLabels[i]}");
                btnGo.transform.SetParent(panelGo.transform, false);
                var bRt = btnGo.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 1f);
                bRt.anchorMax = new Vector2(0.5f, 1f);
                bRt.pivot = new Vector2(0.5f, 1f);
                bRt.anchoredPosition = new Vector2((i - 1) * 206f, -84f);
                bRt.sizeDelta = new Vector2(190f, 46f);
                var bImg = btnGo.AddComponent<Image>();
                if (woodBtnSprite != null)
                {
                    bImg.sprite = woodBtnSprite;
                    bImg.type = Image.Type.Sliced;
                }
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() =>
                {
                    _selectedHistoryStageIdx = idx;
                    GameJuice.Play(SfxId.UiClick, 0.70f, 0.02f);
                    RefreshScoreHistoryModal();
                });
                _historyStageButtons[i] = btn;
                _historyStageImages[i] = bImg;

                var lGo = new GameObject("Label");
                lGo.transform.SetParent(btnGo.transform, false);
                var lRt = lGo.AddComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
                var lTxt = lGo.AddComponent<Text>();
                lTxt.font = fontBold;
                lTxt.fontSize = 18;
                lTxt.alignment = TextAnchor.MiddleCenter;
                lTxt.color = new Color(1f, 0.94f, 0.80f, 1f);
                lTxt.text = HistoryStageLabels[i];
                lTxt.raycastTarget = false;
            }

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btnGo = new GameObject($"Tab_Diff_{HistoryDiffKeys[i]}");
                btnGo.transform.SetParent(panelGo.transform, false);
                var bRt = btnGo.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 1f);
                bRt.anchorMax = new Vector2(0.5f, 1f);
                bRt.pivot = new Vector2(0.5f, 1f);
                bRt.anchoredPosition = new Vector2((i - 1) * 206f, -142f);
                bRt.sizeDelta = new Vector2(190f, 42f);
                var bImg = btnGo.AddComponent<Image>();
                if (woodBtnSprite != null)
                {
                    bImg.sprite = woodBtnSprite;
                    bImg.type = Image.Type.Sliced;
                }
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() =>
                {
                    _selectedHistoryDiffIdx = idx;
                    GameJuice.Play(SfxId.UiClick, 0.70f, 0.02f);
                    RefreshScoreHistoryModal();
                });
                _historyDiffButtons[i] = btn;
                _historyDiffImages[i] = bImg;

                var lGo = new GameObject("Label");
                lGo.transform.SetParent(btnGo.transform, false);
                var lRt = lGo.AddComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
                var lTxt = lGo.AddComponent<Text>();
                lTxt.font = fontBold;
                lTxt.fontSize = 15;
                lTxt.alignment = TextAnchor.MiddleCenter;
                lTxt.color = new Color(1f, 0.94f, 0.80f, 1f);
                lTxt.text = HistoryDiffKeys[i];
                lTxt.raycastTarget = false;
            }

            var plaqueGo = new GameObject("History_Plaque");
            plaqueGo.transform.SetParent(panelGo.transform, false);
            var plRt = plaqueGo.AddComponent<RectTransform>();
            plRt.anchorMin = new Vector2(0.5f, 1f);
            plRt.anchorMax = new Vector2(0.5f, 1f);
            plRt.pivot = new Vector2(0.5f, 1f);
            plRt.anchoredPosition = new Vector2(0f, -200f);
            plRt.sizeDelta = new Vector2(620f, 236f);
            var plImg = plaqueGo.AddComponent<Image>();
            if (plaqueSprite != null)
            {
                plImg.sprite = plaqueSprite;
                plImg.type = Image.Type.Sliced;
            }
            plImg.color = new Color(0.18f, 0.14f, 0.10f, 0.92f);
            plImg.raycastTarget = false;

            var subGo = new GameObject("Subtitle");
            subGo.transform.SetParent(plaqueGo.transform, false);
            var subRt = subGo.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 1f);
            subRt.anchorMax = new Vector2(1f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -14f);
            subRt.sizeDelta = new Vector2(-32f, 28f);
            _historySubtitleText = subGo.AddComponent<Text>();
            _historySubtitleText.font = fontBold;
            _historySubtitleText.fontSize = 15;
            _historySubtitleText.alignment = TextAnchor.MiddleCenter;
            _historySubtitleText.color = new Color(1f, 0.85f, 0.45f, 1f);
            _historySubtitleText.raycastTarget = false;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(plaqueGo.transform, false);
            var bodyRt = bodyGo.AddComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(20f, 16f);
            bodyRt.offsetMax = new Vector2(-20f, -48f);
            _historyBodyText = bodyGo.AddComponent<Text>();
            _historyBodyText.font = fontReg;
            _historyBodyText.fontSize = 17;
            _historyBodyText.lineSpacing = 1.45f;
            _historyBodyText.alignment = TextAnchor.MiddleCenter;
            _historyBodyText.color = new Color(1f, 0.94f, 0.82f, 1f);
            _historyBodyText.raycastTarget = false;

            var backGo = new GameObject("Back_Button");
            backGo.transform.SetParent(panelGo.transform, false);
            var bkRt = backGo.AddComponent<RectTransform>();
            bkRt.anchorMin = new Vector2(0.5f, 0f);
            bkRt.anchorMax = new Vector2(0.5f, 0f);
            bkRt.pivot = new Vector2(0.5f, 0f);
            bkRt.anchoredPosition = new Vector2(0f, 22f);
            bkRt.sizeDelta = new Vector2(220f, 50f);
            var bkImg = backGo.AddComponent<Image>();
            if (woodBtnSprite != null)
            {
                bkImg.sprite = woodBtnSprite;
                bkImg.type = Image.Type.Sliced;
            }
            bkImg.color = new Color(0.88f, 0.80f, 0.72f, 1f);
            var bkBtn = backGo.AddComponent<Button>();
            bkBtn.targetGraphic = bkImg;
            bkBtn.onClick.AddListener(ShowMainButtons);

            var bkTxtGo = new GameObject("Label");
            bkTxtGo.transform.SetParent(backGo.transform, false);
            var bkTxtRt = bkTxtGo.AddComponent<RectTransform>();
            bkTxtRt.anchorMin = Vector2.zero;
            bkTxtRt.anchorMax = Vector2.one;
            bkTxtRt.offsetMin = Vector2.zero;
            bkTxtRt.offsetMax = Vector2.zero;
            var bkTxt = bkTxtGo.AddComponent<Text>();
            bkTxt.font = fontBold;
            bkTxt.fontSize = 18;
            bkTxt.alignment = TextAnchor.MiddleCenter;
            bkTxt.color = new Color(1f, 0.94f, 0.80f, 1f);
            bkTxt.text = "KEMBALI";
            bkTxt.raycastTarget = false;

            RefreshScoreHistoryModal();
            _scoreHistoryModalRoot.SetActive(false);
        }

        private void RefreshScoreHistoryModal()
        {
            Color activeCol = new Color(1.00f, 0.84f, 0.42f, 1f);
            Color idleCol = new Color(0.72f, 0.66f, 0.58f, 1f);
            for (int i = 0; i < 3; i++)
            {
                if (_historyStageImages[i] != null)
                {
                    _historyStageImages[i].color = i == _selectedHistoryStageIdx ? activeCol : idleCol;
                }
                if (_historyDiffImages[i] != null)
                {
                    _historyDiffImages[i].color = i == _selectedHistoryDiffIdx ? activeCol : idleCol;
                }
            }

            int sIdx = Mathf.Clamp(_selectedHistoryStageIdx, 0, 2);
            int dIdx = Mathf.Clamp(_selectedHistoryDiffIdx, 0, 2);
            string diffKey = HistoryDiffKeys[dIdx];
            if (_historySubtitleText != null)
            {
                _historySubtitleText.text = $"{HistoryStageTitles[sIdx]}  |  {diffKey}";
            }
            if (_historyBodyText != null)
            {
                _historyBodyText.text = StyleTracker.FormatRankHistory(HistoryStageScenes[sIdx], diffKey, 0, 5);
            }
        }

        private void CreateSettingsDifficultyButton()
        {
            if (settingsPanel == null || settingsControlsHudButton == null) return;
            var cloneGo = Instantiate(settingsControlsHudButton.gameObject, settingsControlsHudButton.transform.parent);
            cloneGo.name = "Settings_DifficultyButton";
            var btn = cloneGo.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(CycleDifficultySetting);
            }
            _settingsDifficultyText = cloneGo.GetComponentInChildren<Text>(true);

            var layoutGroup = settingsControlsHudButton.transform.parent.GetComponent<LayoutGroup>();
            if (layoutGroup != null)
            {
                cloneGo.transform.SetSiblingIndex(settingsControlsHudButton.transform.GetSiblingIndex() + 1);
            }
            else
            {
                var srcRt = settingsControlsHudButton.GetComponent<RectTransform>();
                var cloneRt = cloneGo.GetComponent<RectTransform>();
                if (srcRt != null && cloneRt != null)
                {
                    float step = srcRt.rect.height + 14f;
                    cloneRt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -step);
                    if (settingsBackButton != null)
                    {
                        var backRt = settingsBackButton.GetComponent<RectTransform>();
                        if (backRt != null && backRt.anchoredPosition.y > cloneRt.anchoredPosition.y - step * 0.8f)
                        {
                            backRt.anchoredPosition += new Vector2(0f, -step);
                        }
                    }
                }
            }
        }

        private void CreateDifficultyModal()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            Font fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font fontReg = Resources.Load<Font>("UI/Silkscreen-Regular") ?? fontBold;
            Sprite modalSprite = Resources.Load<Sprite>("UI/ui_panel_modal");
            Sprite woodBtnSprite = Resources.Load<Sprite>("UI/ui_button_wood");

            _difficultyModalRoot = new GameObject("DifficultySelect_Modal");
            _difficultyModalRoot.transform.SetParent(canvas.transform, false);
            var rootRt = _difficultyModalRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            var scrim = _difficultyModalRoot.AddComponent<Image>();
            scrim.color = new Color(0.05f, 0.04f, 0.03f, 0.72f);

            var panelGo = new GameObject("Modal_Panel");
            panelGo.transform.SetParent(_difficultyModalRoot.transform, false);
            var pRt = panelGo.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.pivot = new Vector2(0.5f, 0.5f);
            pRt.sizeDelta = new Vector2(680f, 440f);
            var pImg = panelGo.AddComponent<Image>();
            if (modalSprite != null)
            {
                pImg.sprite = modalSprite;
                pImg.type = Image.Type.Sliced;
            }
            pImg.color = new Color(0.95f, 0.90f, 0.80f, 1f);

            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(panelGo.transform, false);
            var tRt = titleGo.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -26f);
            tRt.sizeDelta = new Vector2(600f, 42f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = fontBold;
            titleTxt.fontSize = 26;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(1f, 0.89f, 0.59f, 1f);
            titleTxt.text = "PILIH TINGKAT KESULITAN";
            titleTxt.raycastTarget = false;
            var tSh = titleGo.AddComponent<Shadow>();
            tSh.effectColor = new Color(0f, 0f, 0f, 0.8f);
            tSh.effectDistance = new Vector2(2f, -2f);

            string[] titles = { "SANTAI", "NORMAL", "GANAS" };
            string[] descs =
            {
                "5 HP  •  Heal Cepat  •  Musuh & Api Lebih Pelan",
                "5 HP  •  Pengalaman Standar Rimba Tekka",
                "4 HP  •  Musuh Agresif  •  Api Cepat  •  Skor +25%"
            };
            Color[] colors =
            {
                new Color(0.36f, 0.88f, 0.48f, 1f),
                new Color(1.00f, 0.89f, 0.59f, 1f),
                new Color(1.00f, 0.38f, 0.26f, 1f)
            };

            for (int i = 0; i < 3; i++)
            {
                DifficultyLevel lvl = (DifficultyLevel)i;
                var btnGo = new GameObject($"DiffBtn_{titles[i]}");
                btnGo.transform.SetParent(panelGo.transform, false);
                var bRt = btnGo.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 1f);
                bRt.anchorMax = new Vector2(0.5f, 1f);
                bRt.pivot = new Vector2(0.5f, 1f);
                bRt.anchoredPosition = new Vector2(0f, -86f - i * 92f);
                bRt.sizeDelta = new Vector2(580f, 78f);

                var bImg = btnGo.AddComponent<Image>();
                if (woodBtnSprite != null)
                {
                    bImg.sprite = woodBtnSprite;
                    bImg.type = Image.Type.Sliced;
                }
                bImg.color = Color.white;

                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() => SelectDifficultyAndStart(lvl));
                _difficultyButtons[i] = btn;

                var lGo = new GameObject("Name");
                lGo.transform.SetParent(btnGo.transform, false);
                var lRt = lGo.AddComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.5f, 1f);
                lRt.anchorMax = new Vector2(0.5f, 1f);
                lRt.pivot = new Vector2(0.5f, 1f);
                lRt.anchoredPosition = new Vector2(0f, -10f);
                lRt.sizeDelta = new Vector2(540f, 30f);
                var lTxt = lGo.AddComponent<Text>();
                lTxt.font = fontBold;
                lTxt.fontSize = 22;
                lTxt.alignment = TextAnchor.MiddleCenter;
                lTxt.color = colors[i];
                lTxt.text = titles[i];
                lTxt.raycastTarget = false;
                var lSh = lGo.AddComponent<Shadow>();
                lSh.effectColor = new Color(0f, 0f, 0f, 0.85f);
                lSh.effectDistance = new Vector2(2f, -2f);

                var dGo = new GameObject("Desc");
                dGo.transform.SetParent(btnGo.transform, false);
                var dRt = dGo.AddComponent<RectTransform>();
                dRt.anchorMin = new Vector2(0.5f, 0f);
                dRt.anchorMax = new Vector2(0.5f, 0f);
                dRt.pivot = new Vector2(0.5f, 0f);
                dRt.anchoredPosition = new Vector2(0f, 10f);
                dRt.sizeDelta = new Vector2(540f, 24f);
                var dTxt = dGo.AddComponent<Text>();
                dTxt.font = fontReg;
                dTxt.fontSize = 14;
                dTxt.alignment = TextAnchor.MiddleCenter;
                dTxt.color = new Color(0.92f, 0.88f, 0.78f, 0.95f);
                dTxt.text = descs[i];
                dTxt.raycastTarget = false;
            }

            var cancelGo = new GameObject("Cancel_Button");
            cancelGo.transform.SetParent(panelGo.transform, false);
            var cRt = cancelGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 20f);
            cRt.sizeDelta = new Vector2(180f, 44f);
            var cImg = cancelGo.AddComponent<Image>();
            if (woodBtnSprite != null)
            {
                cImg.sprite = woodBtnSprite;
                cImg.type = Image.Type.Sliced;
            }
            cImg.color = new Color(0.85f, 0.75f, 0.72f, 1f);
            var cBtn = cancelGo.AddComponent<Button>();
            cBtn.targetGraphic = cImg;
            cBtn.onClick.AddListener(CancelDifficultyModal);

            var cTxtGo = new GameObject("Label");
            cTxtGo.transform.SetParent(cancelGo.transform, false);
            var ctRt = cTxtGo.AddComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = Vector2.zero;
            ctRt.offsetMax = Vector2.zero;
            var cTxt = cTxtGo.AddComponent<Text>();
            cTxt.font = fontBold;
            cTxt.fontSize = 16;
            cTxt.alignment = TextAnchor.MiddleCenter;
            cTxt.color = new Color(1f, 0.92f, 0.80f, 1f);
            cTxt.text = "BATAL";
            cTxt.raycastTarget = false;

            _difficultyModalRoot.SetActive(false);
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

            // Subtle wildfire ambient glow pulsing behind particles
            var glowGo = new GameObject("Lobby_FireGlow");
            glowGo.transform.SetParent(_particleParent, false);
            var glowRt = glowGo.AddComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.offsetMin = Vector2.zero;
            glowRt.offsetMax = Vector2.zero;
            _lobbyFireGlow = glowGo.AddComponent<Image>();
            _lobbyFireGlow.color = new Color(1f, 0.36f, 0.10f, 0.06f);
            _lobbyFireGlow.raycastTarget = false;

            const int count = 30;
            _ambientParticles = new AmbientParticle[count];
            for (int i = 0; i < count; i++)
            {
                byte kind = i < 8 ? (byte)0 : (i < 22 ? (byte)1 : (byte)2);
                var pGo = new GameObject(kind == 0 ? $"Leaf_{i}" : (kind == 1 ? $"Ember_{i}" : $"Smoke_{i}"));
                pGo.transform.SetParent(_particleParent, false);
                var rt = pGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                if (kind == 1)
                {
                    rt.sizeDelta = new Vector2(8f, 8f);
                    rt.anchoredPosition = new Vector2(Random.Range(80f, 920f), Random.Range(-520f, 380f));
                }
                else if (kind == 2)
                {
                    rt.sizeDelta = new Vector2(Random.Range(40f, 76f), Random.Range(24f, 44f));
                    rt.anchoredPosition = new Vector2(Random.Range(60f, 920f), Random.Range(-480f, 460f));
                }
                else
                {
                    rt.sizeDelta = new Vector2(12f, 8f);
                    rt.anchoredPosition = new Vector2(Random.Range(-920f, -60f), Random.Range(-360f, 520f));
                }

                var img = pGo.AddComponent<Image>();
                img.raycastTarget = false;
                if (kind == 2) img.sprite = GetOrCreateSmokeSprite();
                Color col = kind switch
                {
                    1 => i % 2 == 0 ? new Color(1f, 0.62f, 0.20f, 0.85f) : new Color(1f, 0.34f, 0.14f, 0.80f),
                    2 => new Color(0.18f, 0.14f, 0.14f, 0.22f),
                    _ => i % 2 == 0 ? new Color(0.45f, 0.78f, 0.38f, 0.80f) : new Color(0.62f, 0.88f, 0.44f, 0.75f)
                };
                img.color = col;

                _ambientParticles[i] = new AmbientParticle
                {
                    Rect = rt,
                    Img = img,
                    Kind = kind,
                    BaseAlpha = col.a,
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    Vel = kind switch
                    {
                        1 => new Vector2(Random.Range(-32f, -10f), Random.Range(38f, 86f)),
                        2 => new Vector2(Random.Range(-22f, -8f), Random.Range(20f, 42f)),
                        _ => new Vector2(Random.Range(16f, 34f), Random.Range(-42f, -20f))
                    }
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

            if (stageTutorialButton != null) stageTutorialButton.onClick.AddListener(LoadStageTutorial);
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

            if (stageTutorialButton != null) stageTutorialButton.onClick.RemoveListener(LoadStageTutorial);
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

            if (_lobbyFireGlow != null)
            {
                float tGlow = Time.time;
                float flicker = 0.5f + 0.5f * Mathf.Sin(tGlow * 4.2f) * Mathf.Cos(tGlow * 2.7f);
                _lobbyFireGlow.color = new Color(1f, 0.36f, 0.10f, 0.04f + 0.07f * flicker);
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
                    pos.x += Mathf.Sin(t * 2.2f + p.Phase) * (p.Kind == 1 ? 10f : 16f) * dt;
                    if (p.Kind == 1)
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
                    else if (p.Kind == 2)
                    {
                        if (pos.y > 580f || pos.x < -180f)
                        {
                            pos = new Vector2(Random.Range(120f, 940f), Random.Range(-580f, -480f));
                        }
                        if (p.Img != null)
                        {
                            Color c = p.Img.color;
                            c.a = p.BaseAlpha * (0.75f + 0.25f * Mathf.Sin(t * 1.9f + p.Phase));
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
                if (_difficultyModalRoot != null && _difficultyModalRoot.activeSelf)
                {
                    CancelDifficultyModal();
                }
                else if ((stageSelectPanel != null && stageSelectPanel.activeSelf) ||
                    (settingsPanel != null && settingsPanel.activeSelf) ||
                    (controlsPanel != null && controlsPanel.activeSelf) ||
                    (_scoreHistoryModalRoot != null && _scoreHistoryModalRoot.activeSelf))
                {
                    ShowMainButtons();
                }
            }
        }

        public void StartAdventure()
        {
            if (_isLoading || CutscenePlayer.IsPlaying) return;
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            _pendingDifficultyScene = "Stage_0_Tutorial";
            _pendingPlayOpeningCutscene = true;
            _difficultyOpenedFromStageSelect = false;
            if (_difficultyModalRoot != null)
            {
                if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
                if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
                if (settingsPanel != null) settingsPanel.SetActive(false);
                if (controlsPanel != null) controlsPanel.SetActive(false);
                if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
                _difficultyModalRoot.transform.SetAsLastSibling();
                _difficultyModalRoot.SetActive(true);
                int curIdx = Mathf.Clamp((int)GameDifficulty.Current, 0, 2);
                FocusButton(_difficultyButtons[curIdx]);
                return;
            }
            CutscenePlayer.PlayOpeningCutscene(() => LoadStage("Stage_0_Tutorial"));
        }

        private void OpenDifficultyForStage(string sceneName)
        {
            if (_isLoading || CutscenePlayer.IsPlaying) return;
            _pendingDifficultyScene = sceneName;
            _pendingPlayOpeningCutscene = false;
            _difficultyOpenedFromStageSelect = true;
            if (_difficultyModalRoot != null)
            {
                GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
                if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
                if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
                if (settingsPanel != null) settingsPanel.SetActive(false);
                if (controlsPanel != null) controlsPanel.SetActive(false);
                if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
                _difficultyModalRoot.transform.SetAsLastSibling();
                _difficultyModalRoot.SetActive(true);
                int curIdx = Mathf.Clamp((int)GameDifficulty.Current, 0, 2);
                FocusButton(_difficultyButtons[curIdx]);
                return;
            }
            LoadStage(sceneName);
        }

        private void CancelDifficultyModal()
        {
            if (_difficultyOpenedFromStageSelect)
            {
                if (_difficultyModalRoot != null) _difficultyModalRoot.SetActive(false);
                _difficultyOpenedFromStageSelect = false;
                OpenStageSelect();
                return;
            }
            ShowMainButtons();
        }

        public void SelectDifficultyAndStart(DifficultyLevel level)
        {
            if (_isLoading || CutscenePlayer.IsPlaying) return;
            GameDifficulty.Set(level);
            RefreshSettingsLabels();
            if (_difficultyModalRoot != null) _difficultyModalRoot.SetActive(false);
            _difficultyOpenedFromStageSelect = false;
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            string targetScene = string.IsNullOrEmpty(_pendingDifficultyScene) ? "Stage_0_Tutorial" : _pendingDifficultyScene;
            if (_pendingPlayOpeningCutscene)
            {
                CutscenePlayer.PlayOpeningCutscene(() => LoadStage(targetScene));
            }
            else
            {
                LoadStage(targetScene);
            }
        }

        private void LoadStageTutorial() => LoadStage("Stage_0_Tutorial");
        private void LoadStage1() => OpenDifficultyForStage("Stage_1_1");
        private void LoadStage2() => OpenDifficultyForStage("Stage_1_2");
        private void LoadStage3() => OpenDifficultyForStage("Stage_1_3_Boss");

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
            if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(true);
            FocusButton(stageTutorialButton != null ? stageTutorialButton : stage1Button);
        }

        public void OpenScoreHistory()
        {
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            _selectedHistoryStageIdx = 0;
            _selectedHistoryDiffIdx = 1;
            RefreshScoreHistoryModal();
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (_difficultyModalRoot != null) _difficultyModalRoot.SetActive(false);
            if (_scoreHistoryModalRoot != null)
            {
                _scoreHistoryModalRoot.transform.SetAsLastSibling();
                _scoreHistoryModalRoot.SetActive(true);
            }
            FocusButton(_historyStageButtons[0]);
        }

        public void OpenSettings()
        {
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            RefreshSettingsLabels();
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            FocusButton(settingsMusicButton);
        }

        public void OpenControls()
        {
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(true);
            FocusButton(controlsBackButton);
        }

        public void ShowMainButtons()
        {
            GameJuice.Play(SfxId.UiBack, 0.68f, 0.02f);
            if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (_scoreHistoryModalRoot != null) _scoreHistoryModalRoot.SetActive(false);
            if (_difficultyModalRoot != null) _difficultyModalRoot.SetActive(false);
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(true);
            FocusButton(startButton);
        }

        public void CycleDifficultySetting()
        {
            GameDifficulty.CycleNext();
            RefreshSettingsLabels();
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
        }

        public void ToggleMusicSetting()
        {
            BgmManager.CycleMusicVolume();
            RefreshSettingsLabels();
            GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
        }

        public void CycleSfxSetting()
        {
            GameJuice.CycleSfxVolume();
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
            bool controlsOn = PlayerPrefs.GetInt(StageFlowManager.ShowControlsPrefKey, 1) == 1;
            if (_settingsMusicText != null) _settingsMusicText.text = $"MUSIK: {Mathf.RoundToInt(BgmManager.MusicVolume * 100f)}%";
            if (_settingsSfxText != null) _settingsSfxText.text = $"SFX: {Mathf.RoundToInt(GameJuice.SfxVolume * 100f)}%";
            if (_settingsControlsHudText != null) _settingsControlsHudText.text = controlsOn ? "INFO KONTROL: ON" : "INFO KONTROL: OFF";
            if (_settingsDifficultyText != null) _settingsDifficultyText.text = $"KESULITAN: {GameDifficulty.DisplayName}";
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
