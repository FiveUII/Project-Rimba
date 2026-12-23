using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ProjectRimba.Systems;

namespace ProjectRimba.UI
{
    /// <summary>
    /// Fullscreen hi-bit storyboard cutscene player with Ken Burns pan/zoom, fade transitions,
    /// typewriter narration, tap-Space/click advance, and 2-second hold-Space skip bar.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        public enum CutsceneFxMood
        {
            None,
            TvBroadcast,
            ForestPeace,
            LoggingMist,
            FieryVow,
            ArsonFire,
            WildfireChase,
            MonsoonRain,
            MineTeaser
        }

        public struct CutsceneSlide
        {
            public string ResourcePath;
            public string Header;
            public string Narration;
            public float HoldDuration;
            public bool DropMusicPitch;
            public CutsceneFxMood FxMood;

            public CutsceneSlide(string resourcePath, string header, string narration, float holdDuration = 5.5f, bool dropMusicPitch = false, CutsceneFxMood fxMood = CutsceneFxMood.None)
            {
                ResourcePath = resourcePath;
                Header = header;
                Narration = narration;
                HoldDuration = holdDuration;
                DropMusicPitch = dropMusicPitch;
                FxMood = fxMood;
            }
        }

        private struct FxParticle
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Phase;
            public float BaseAlpha;
            public float SizeW;
            public float SizeH;
        }

        private const int FxPoolSize = 48;

        public static bool IsPlaying { get; private set; }

        private const float SkipHoldDuration = 2.0f;
        private const float TapReleaseThreshold = 0.35f;
        private const float TypewriterSpeed = 38f;
        private const float FadeDuration = 0.35f;

        private static CutscenePlayer _instance;

        private Canvas _canvas;
        private RawImage _slideImage;
        private RectTransform _slideRect;
        private Image _fadeOverlay;
        private Image _headerTabImage;
        private Text _headerText;
        private Text _narrationText;
        private Text _promptText;
        private GameObject _advanceBadge;
        private RectTransform _advanceBadgeRect;
        private Image _skipFillImage;
        private GameObject _skipContainer;
        private CanvasGroup _skipCanvasGroup;
        private GameObject _slidePipsRoot;
        private Image[] _slidePips;
        private Font _fontBold;
        private Font _fontRegular;

        private CutsceneSlide[] _slides;
        private int _slideIndex;
        private float _slideElapsed;
        private float _charProgress;
        private int _lastCharCount = -1;
        private float _fadeAlpha = 1f;
        private bool _fadingOut;
        private bool _closingCutscene;
        private float _spaceHoldTime;
        private bool _spaceWasHeld;
        private float _preTimeScale = 1f;
        private Action _onComplete;
        private Texture2D _currentTex;
        private Image _fxTintOverlay;
        private RawImage _fxScanlineOverlay;
        private Texture2D _scanlineTex;
        private Image _fxStaticBar;
        private RectTransform _fxStaticBarRect;
        private GameObject _fxLiveBadge;
        private Image _fxLiveDot;
        private FxParticle[] _fxPool;
        private int _fxActiveCount;
        private CutsceneFxMood _currentFxMood;
        private float _fxTime;

        private static readonly Color PipActiveColor = new Color(1f, 0.847f, 0.459f, 1f);
        private static readonly Color PipDoneColor = new Color(0.424f, 0.600f, 0.361f, 1f);
        private static readonly Color PipPendingColor = new Color(0.184f, 0.227f, 0.239f, 1f);
        private static readonly Color HeaderGoldColor = new Color(1f, 0.847f, 0.459f, 1f);
        private static readonly Color HeaderEmberColor = new Color(1f, 0.478f, 0.239f, 1f);
        private static readonly Color HeaderTabEmberTint = new Color(0.84f, 0.56f, 0.48f, 1f);
        private static readonly Color CreamTextColor = new Color(0.992f, 0.878f, 0.749f, 1f);
        private static readonly Color PixelShadowColor = new Color(0.102f, 0.149f, 0.169f, 0.95f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPlaying = false;
            _instance = null;
        }

        private static CutscenePlayer EnsureInstance()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("CutscenePlayer_Runtime");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CutscenePlayer>();
            _instance.BuildUi();
            return _instance;
        }

        public static void PlayOpeningCutscene(Action onComplete)
        {
            var slides = new[]
            {
                new CutsceneSlide(
                    "Cutscenes/cutscene_open_01_tv",
                    "SIARAN BERITA — PULAU TEKKA",
                    "BERITA TERKINI: PEMBALAKAN LIAR KEMBALI MELANDA KAWASAN RIMBA PULAU TEKKA.",
                    6.0f,
                    fxMood: CutsceneFxMood.TvBroadcast),
                new CutsceneSlide(
                    "Cutscenes/cutscene_open_02_peace",
                    "RIMBA TEKKA",
                    "BAGI DUNIA LUAR, ITU HANYA BERITA. BAGI PENGHUNI RIMBA, INILAH RUMAH MEREKA.",
                    6.5f,
                    fxMood: CutsceneFxMood.ForestPeace),
                new CutsceneSlide(
                    "Cutscenes/cutscene_open_03_invasion",
                    "PEMBALAKAN & PENANGKAPAN",
                    "DARI BALIK SEMAK, ORANGUTAN MELIHAT ULAR PITON DAN BURUNG ENGGANG DITANGKAP PARA PEMBALAK!",
                    6.5f,
                    fxMood: CutsceneFxMood.LoggingMist),
                new CutsceneSlide(
                    "Cutscenes/cutscene_open_04_vow",
                    "BALAS DENDAM RIMBA",
                    "AMARA MEMBARA DI MATANYA. SAATNYA MEMBEBASKAN MEREKA DAN MENGHENTIKAN PEMBALAK ITU!",
                    6.0f,
                    fxMood: CutsceneFxMood.FieryVow),
            };
            BgmManager.PlayCutsceneIntroTheme();
            EnsureInstance().StartSequence(slides, onComplete);
        }

        public static void PlayStage1To2Cutscene(Action onComplete)
        {
            var slides = new[]
            {
                new CutsceneSlide(
                    "Cutscenes/cutscene_mid_1to2_arson",
                    "PEMBALAKAN MENJADI PEMBAKARAN",
                    "PARA PEMBALAK MULAI MENYULUT API KE BEKAS TEBANGAN — RIMBA TEKKA BERUBAH MENJADI LAUTAN BARA!",
                    6.5f,
                    fxMood: CutsceneFxMood.ArsonFire),
            };
            BgmManager.PlayCutsceneIntroTheme();
            EnsureInstance().StartSequence(slides, onComplete);
        }

        public static void PlayStage2To3Cutscene(Action onComplete)
        {
            var slides = new[]
            {
                new CutsceneSlide(
                    "Cutscenes/cutscene_mid_2to3_wildfire",
                    "KEBAKARAN HUTAN MELUAS!",
                    "DINDING API RAKSASA MENGEJAR DARI BELAKANG! HANYA ADA SATU JALAN: LARI DAN HADAPI DALANGNYA!",
                    6.5f,
                    fxMood: CutsceneFxMood.WildfireChase),
            };
            BgmManager.PlayCutsceneIntroTheme();
            EnsureInstance().StartSequence(slides, onComplete);
        }

        public static void PlayEndingCutscene(Action onComplete)
        {
            var slides = new[]
            {
                new CutsceneSlide(
                    "Cutscenes/cutscene_end_01_rain",
                    "API TELAH PADAM",
                    "HUJAN MONSUN AKHIRNYA TURUN, MEMADAMKAN SISA BARA DI KAMP PEMBALAKAN.",
                    6.0f,
                    fxMood: CutsceneFxMood.MonsoonRain),
                new CutsceneSlide(
                    "Cutscenes/cutscene_end_02_reunion",
                    "RIMBA TEKKA BERTUNAS",
                    "BERSAMA ULAR PITON DAN BURUNG ENGGANG, HUTAN TEKKA KEMBALI BERNAPAS.",
                    6.0f,
                    fxMood: CutsceneFxMood.MonsoonRain),
                new CutsceneSlide(
                    "Cutscenes/cutscene_end_03_mine_teaser",
                    "BERSAMBUNG — LATAR 2: TAMBANG",
                    "NAMUN DI BALIK PEGUNUNGAN TEKKA, DERU MESIN TAMBANG BARU MULAI MENGERUK TANAH...",
                    6.5f,
                    dropMusicPitch: true,
                    fxMood: CutsceneFxMood.MineTeaser),
            };
            BgmManager.PlayCutsceneEndingTheme();
            EnsureInstance().StartSequence(slides, onComplete);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void BuildFxLayer(Transform canvasParent)
        {
            var fxRoot = new GameObject("Cutscene_FxLayer");
            fxRoot.transform.SetParent(canvasParent, false);
            var fxRt = fxRoot.AddComponent<RectTransform>();
            fxRt.anchorMin = Vector2.zero;
            fxRt.anchorMax = Vector2.one;
            fxRt.offsetMin = Vector2.zero;
            fxRt.offsetMax = Vector2.zero;

            // Fullscreen tint wash for firelight / monsoon / beacon pulses
            var tintGo = new GameObject("Fx_TintOverlay");
            tintGo.transform.SetParent(fxRoot.transform, false);
            var tintRt = tintGo.AddComponent<RectTransform>();
            tintRt.anchorMin = Vector2.zero;
            tintRt.anchorMax = Vector2.one;
            tintRt.offsetMin = Vector2.zero;
            tintRt.offsetMax = Vector2.zero;
            _fxTintOverlay = tintGo.AddComponent<Image>();
            _fxTintOverlay.color = Color.clear;
            _fxTintOverlay.raycastTarget = false;

            // Pre-allocated particle pool (zero GC in Update)
            _fxPool = new FxParticle[FxPoolSize];
            for (int i = 0; i < FxPoolSize; i++)
            {
                var pGo = new GameObject($"FxP_{i}");
                pGo.transform.SetParent(fxRoot.transform, false);
                var pRt = pGo.AddComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.5f, 0.5f);
                pRt.anchorMax = new Vector2(0.5f, 0.5f);
                pRt.sizeDelta = new Vector2(8f, 8f);
                var pImg = pGo.AddComponent<Image>();
                pImg.raycastTarget = false;
                pGo.SetActive(false);
                _fxPool[i] = new FxParticle { Rect = pRt, Img = pImg };
            }

            // CRT scanlines for TvBroadcast
            _scanlineTex = new Texture2D(1, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            _scanlineTex.SetPixels(new[]
            {
                new Color(0f, 0f, 0f, 0.24f),
                new Color(0f, 0f, 0f, 0.00f),
                new Color(0f, 0f, 0f, 0.08f),
                new Color(0f, 0f, 0f, 0.00f)
            });
            _scanlineTex.Apply();

            var scanGo = new GameObject("Fx_Scanlines");
            scanGo.transform.SetParent(fxRoot.transform, false);
            var scanRt = scanGo.AddComponent<RectTransform>();
            scanRt.anchorMin = Vector2.zero;
            scanRt.anchorMax = Vector2.one;
            scanRt.offsetMin = Vector2.zero;
            scanRt.offsetMax = Vector2.zero;
            _fxScanlineOverlay = scanGo.AddComponent<RawImage>();
            _fxScanlineOverlay.texture = _scanlineTex;
            _fxScanlineOverlay.uvRect = new Rect(0f, 0f, 1f, 135f);
            _fxScanlineOverlay.raycastTarget = false;
            scanGo.SetActive(false);

            // Scrolling horizontal TV static bar
            var barGo = new GameObject("Fx_StaticBar");
            barGo.transform.SetParent(fxRoot.transform, false);
            _fxStaticBarRect = barGo.AddComponent<RectTransform>();
            _fxStaticBarRect.anchorMin = new Vector2(0f, 0.5f);
            _fxStaticBarRect.anchorMax = new Vector2(1f, 0.5f);
            _fxStaticBarRect.sizeDelta = new Vector2(0f, 18f);
            _fxStaticBar = barGo.AddComponent<Image>();
            _fxStaticBar.color = new Color(1f, 1f, 1f, 0.08f);
            _fxStaticBar.raycastTarget = false;
            barGo.SetActive(false);

            // Blinking LIVE badge (safe upper-left below top bar)
            _fxLiveBadge = new GameObject("Fx_LiveBadge");
            _fxLiveBadge.transform.SetParent(fxRoot.transform, false);
            var liveRt = _fxLiveBadge.AddComponent<RectTransform>();
            liveRt.anchorMin = new Vector2(0f, 1f);
            liveRt.anchorMax = new Vector2(0f, 1f);
            liveRt.pivot = new Vector2(0f, 1f);
            liveRt.anchoredPosition = new Vector2(46f, -96f);
            liveRt.sizeDelta = new Vector2(118f, 34f);
            var liveBg = _fxLiveBadge.AddComponent<Image>();
            liveBg.color = new Color(0.06f, 0.08f, 0.10f, 0.78f);
            liveBg.raycastTarget = false;

            var dotGo = new GameObject("Live_Dot");
            dotGo.transform.SetParent(_fxLiveBadge.transform, false);
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0f, 0.5f);
            dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(20f, 0f);
            dotRt.sizeDelta = new Vector2(14f, 14f);
            _fxLiveDot = dotGo.AddComponent<Image>();
            _fxLiveDot.color = new Color(0.96f, 0.24f, 0.20f, 1f);
            _fxLiveDot.raycastTarget = false;

            var txtGo = new GameObject("Live_Text");
            txtGo.transform.SetParent(_fxLiveBadge.transform, false);
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(36f, 0f);
            txtRt.offsetMax = Vector2.zero;
            var liveTxt = txtGo.AddComponent<Text>();
            liveTxt.font = _fontBold;
            liveTxt.fontSize = 16;
            liveTxt.alignment = TextAnchor.MiddleLeft;
            liveTxt.color = CreamTextColor;
            liveTxt.text = "LIVE";
            liveTxt.raycastTarget = false;
            _fxLiveBadge.SetActive(false);
        }

        private void ConfigureFxForMood(CutsceneFxMood mood)
        {
            if (_fxPool == null) return;
            bool isTv = mood == CutsceneFxMood.TvBroadcast;
            if (_fxScanlineOverlay != null) _fxScanlineOverlay.gameObject.SetActive(isTv);
            if (_fxStaticBar != null) _fxStaticBar.gameObject.SetActive(isTv);
            if (_fxLiveBadge != null) _fxLiveBadge.SetActive(isTv);
            if (_fxTintOverlay != null) _fxTintOverlay.color = Color.clear;

            _fxActiveCount = mood switch
            {
                CutsceneFxMood.TvBroadcast => 12,
                CutsceneFxMood.ForestPeace => 28,
                CutsceneFxMood.LoggingMist => 22,
                CutsceneFxMood.FieryVow => 36,
                CutsceneFxMood.ArsonFire => 40,
                CutsceneFxMood.WildfireChase => 48,
                CutsceneFxMood.MonsoonRain => 48,
                CutsceneFxMood.MineTeaser => 24,
                _ => 0
            };

            for (int i = 0; i < _fxPool.Length; i++)
            {
                bool active = i < _fxActiveCount;
                _fxPool[i].Img.gameObject.SetActive(active);
                if (!active) continue;

                FxParticle p = _fxPool[i];
                p.Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Color c = Color.white;
                float rot = 0f;

                switch (mood)
                {
                    case CutsceneFxMood.TvBroadcast:
                        p.SizeW = 14f; p.SizeH = 10f;
                        p.Pos = new Vector2(UnityEngine.Random.Range(-850f, 850f), UnityEngine.Random.Range(-420f, 420f));
                        p.Vel = new Vector2(UnityEngine.Random.Range(-22f, 22f), UnityEngine.Random.Range(24f, 52f));
                        c = new Color(0.86f, 0.90f, 0.92f, 0.22f);
                        break;
                    case CutsceneFxMood.ForestPeace:
                        bool isPollen = i % 3 == 0;
                        p.SizeW = isPollen ? 6f : 12f; p.SizeH = isPollen ? 6f : 8f;
                        p.Pos = new Vector2(UnityEngine.Random.Range(-960f, 960f), UnityEngine.Random.Range(-500f, 520f));
                        p.Vel = isPollen
                            ? new Vector2(UnityEngine.Random.Range(14f, 34f), UnityEngine.Random.Range(-10f, 18f))
                            : new Vector2(UnityEngine.Random.Range(22f, 54f), UnityEngine.Random.Range(-72f, -34f));
                        c = isPollen
                            ? new Color(1f, 0.94f, 0.62f, 0.52f)
                            : (i % 2 == 0 ? new Color(0.45f, 0.78f, 0.38f, 0.72f) : new Color(0.62f, 0.88f, 0.44f, 0.65f));
                        break;
                    case CutsceneFxMood.LoggingMist:
                        bool isMist = i < 10;
                        p.SizeW = isMist ? UnityEngine.Random.Range(180f, 340f) : 6f;
                        p.SizeH = isMist ? UnityEngine.Random.Range(38f, 68f) : 6f;
                        p.Pos = new Vector2(UnityEngine.Random.Range(-960f, 960f), isMist ? UnityEngine.Random.Range(-260f, 120f) : UnityEngine.Random.Range(-420f, 420f));
                        p.Vel = isMist ? new Vector2(UnityEngine.Random.Range(20f, 42f), 0f) : new Vector2(UnityEngine.Random.Range(18f, 46f), UnityEngine.Random.Range(-18f, 18f));
                        c = isMist ? new Color(0.76f, 0.82f, 0.80f, 0.11f) : new Color(0.84f, 0.74f, 0.58f, 0.40f);
                        break;
                    case CutsceneFxMood.FieryVow:
                        p.SizeW = UnityEngine.Random.Range(6f, 11f); p.SizeH = p.SizeW;
                        p.Pos = new Vector2(UnityEngine.Random.Range(-940f, 940f), UnityEngine.Random.Range(-520f, 520f));
                        p.Vel = new Vector2(UnityEngine.Random.Range(-40f, 28f), UnityEngine.Random.Range(70f, 155f));
                        c = i % 2 == 0 ? new Color(1f, 0.68f, 0.22f, 0.86f) : new Color(1f, 0.34f, 0.12f, 0.80f);
                        break;
                    case CutsceneFxMood.ArsonFire:
                        bool isSmoke = i >= 28;
                        p.SizeW = isSmoke ? UnityEngine.Random.Range(42f, 84f) : UnityEngine.Random.Range(6f, 10f);
                        p.SizeH = isSmoke ? UnityEngine.Random.Range(28f, 52f) : p.SizeW;
                        p.Pos = new Vector2(UnityEngine.Random.Range(120f, 960f), UnityEngine.Random.Range(-460f, 520f));
                        p.Vel = isSmoke
                            ? new Vector2(UnityEngine.Random.Range(-36f, -12f), UnityEngine.Random.Range(38f, 80f))
                            : new Vector2(UnityEngine.Random.Range(-55f, -10f), UnityEngine.Random.Range(85f, 180f));
                        c = isSmoke
                            ? new Color(0.14f, 0.12f, 0.14f, 0.26f)
                            : (i % 2 == 0 ? new Color(1f, 0.62f, 0.18f, 0.85f) : new Color(1f, 0.32f, 0.12f, 0.82f));
                        break;
                    case CutsceneFxMood.WildfireChase:
                        p.SizeW = UnityEngine.Random.Range(10f, 22f); p.SizeH = UnityEngine.Random.Range(5f, 9f);
                        p.Pos = new Vector2(UnityEngine.Random.Range(-980f, 980f), UnityEngine.Random.Range(-500f, 500f));
                        p.Vel = new Vector2(UnityEngine.Random.Range(240f, 520f), UnityEngine.Random.Range(60f, 190f));
                        rot = 22f;
                        c = i % 3 == 0 ? new Color(1f, 0.86f, 0.40f, 0.90f) : new Color(1f, 0.42f, 0.14f, 0.85f);
                        break;
                    case CutsceneFxMood.MonsoonRain:
                        p.SizeW = 4f; p.SizeH = UnityEngine.Random.Range(34f, 52f);
                        p.Pos = new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(-540f, 540f));
                        p.Vel = new Vector2(-240f, -940f);
                        rot = -14f;
                        c = i % 2 == 0 ? new Color(0.76f, 0.88f, 0.96f, 0.42f) : new Color(0.62f, 0.78f, 0.90f, 0.32f);
                        break;
                    case CutsceneFxMood.MineTeaser:
                        p.SizeW = UnityEngine.Random.Range(6f, 10f); p.SizeH = p.SizeW;
                        p.Pos = new Vector2(UnityEngine.Random.Range(-960f, 960f), UnityEngine.Random.Range(-480f, 480f));
                        p.Vel = new Vector2(UnityEngine.Random.Range(14f, 38f), UnityEngine.Random.Range(-16f, 22f));
                        c = i % 3 == 0 ? new Color(1f, 0.62f, 0.24f, 0.45f) : new Color(0.68f, 0.66f, 0.64f, 0.32f);
                        break;
                }

                p.BaseAlpha = c.a;
                p.Rect.sizeDelta = new Vector2(p.SizeW, p.SizeH);
                p.Rect.anchoredPosition = p.Pos;
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, rot);
                p.Img.color = c;
                _fxPool[i] = p;
            }
        }

        private void UpdateSlideFx(CutsceneFxMood mood, float dt)
        {
            if (_fxPool == null) return;
            _fxTime += dt;

            // Mood tint wash
            if (_fxTintOverlay != null)
            {
                float flick = 0.5f + 0.5f * Mathf.Sin(_fxTime * 11f) * Mathf.Cos(_fxTime * 6.3f);
                _fxTintOverlay.color = mood switch
                {
                    CutsceneFxMood.FieryVow => new Color(1f, 0.30f, 0.08f, 0.04f + 0.07f * flick),
                    CutsceneFxMood.ArsonFire => new Color(1f, 0.42f, 0.12f, 0.04f + 0.06f * flick),
                    CutsceneFxMood.WildfireChase => new Color(1f, 0.34f, 0.10f, 0.06f + 0.09f * flick),
                    CutsceneFxMood.MonsoonRain => new Color(0.18f, 0.30f, 0.42f, 0.08f),
                    CutsceneFxMood.MineTeaser => new Color(1f, 0.46f, 0.14f, 0.02f + 0.06f * (0.5f + 0.5f * Mathf.Sin(_fxTime * 3.1f))),
                    _ => Color.clear
                };
            }

            if (mood == CutsceneFxMood.TvBroadcast)
            {
                if (_fxStaticBarRect != null)
                {
                    float y = Mathf.Repeat(540f - _fxTime * 140f, 1080f) - 540f;
                    _fxStaticBarRect.anchoredPosition = new Vector2(0f, y);
                }
                if (_fxLiveDot != null)
                {
                    _fxLiveDot.enabled = (Mathf.FloorToInt(_fxTime * 2.2f) % 2) == 0;
                }
            }

            for (int i = 0; i < _fxActiveCount; i++)
            {
                FxParticle p = _fxPool[i];
                p.Pos += p.Vel * dt;
                if (mood == CutsceneFxMood.ForestPeace || mood == CutsceneFxMood.FieryVow)
                {
                    p.Pos.x += Mathf.Sin(_fxTime * 2.4f + p.Phase) * 26f * dt;
                }

                if (p.Pos.x > 1040f) p.Pos.x = -1040f;
                else if (p.Pos.x < -1040f) p.Pos.x = 1040f;
                if (p.Pos.y > 580f) p.Pos.y = -560f;
                else if (p.Pos.y < -580f) p.Pos.y = 560f;

                p.Rect.anchoredPosition = p.Pos;
                if (mood == CutsceneFxMood.FieryVow || mood == CutsceneFxMood.ArsonFire || mood == CutsceneFxMood.WildfireChase)
                {
                    Color c = p.Img.color;
                    c.a = p.BaseAlpha * (0.65f + 0.35f * Mathf.Sin(_fxTime * 8.5f + p.Phase));
                    p.Img.color = c;
                }
                else if (mood == CutsceneFxMood.ForestPeace && p.SizeW >= 10f)
                {
                    p.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_fxTime * 2.8f + p.Phase) * 30f);
                }
                _fxPool[i] = p;
            }
        }

        private void OnDestroy()
        {
            if (IsPlaying)
            {
                IsPlaying = false;
                Time.timeScale = _preTimeScale;
            }
            if (_instance == this) _instance = null;
        }

        private void BuildUi()
        {
            _fontBold = Resources.Load<Font>("UI/Silkscreen-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _fontRegular = Resources.Load<Font>("UI/Silkscreen-Regular") ?? _fontBold;

            Sprite plaqueSprite = Resources.Load<Sprite>("UI/ui_panel_plaque");
            Sprite woodTabSprite = Resources.Load<Sprite>("UI/ui_button_wood");
            Sprite keycapSprite = Resources.Load<Sprite>("UI/ui_keycap_pill");
            Sprite barFrameSprite = Resources.Load<Sprite>("UI/ui_bar_frame");
            Sprite barFillSprite = Resources.Load<Sprite>("UI/ui_bar_fill_adrenaline");

            var canvasGo = new GameObject("Cutscene_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 600;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Solid dark background so no gameplay leaks behind aspect edges
            var bgGo = new GameObject("Cutscene_BG");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.039f, 0.059f, 0.071f, 1f);
            bgImg.raycastTarget = true;

            // Fullscreen 16:9 RawImage slide
            var slideGo = new GameObject("Cutscene_Slide");
            slideGo.transform.SetParent(canvasGo.transform, false);
            _slideRect = slideGo.AddComponent<RectTransform>();
            _slideRect.anchorMin = Vector2.zero;
            _slideRect.anchorMax = Vector2.one;
            _slideRect.offsetMin = Vector2.zero;
            _slideRect.offsetMax = Vector2.zero;
            _slideImage = slideGo.AddComponent<RawImage>();
            _slideImage.color = Color.white;
            _slideImage.raycastTarget = false;
            var fitter = slideGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 480f / 270f;

            // Pooled live pixel-art FX layer (always below letterbox bars & dialog box)
            BuildFxLayer(canvasGo.transform);

            // Cinema letterbox bars
            var topBarGo = new GameObject("Cutscene_TopBar");
            topBarGo.transform.SetParent(canvasGo.transform, false);
            var topBarRt = topBarGo.AddComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(0.5f, 1f);
            topBarRt.offsetMin = new Vector2(0f, -68f);
            topBarRt.offsetMax = Vector2.zero;
            var topBarImg = topBarGo.AddComponent<Image>();
            topBarImg.color = new Color(0.039f, 0.059f, 0.071f, 0.94f);
            topBarImg.raycastTarget = false;

            var bottomBarGo = new GameObject("Cutscene_BottomBar");
            bottomBarGo.transform.SetParent(canvasGo.transform, false);
            var bottomBarRt = bottomBarGo.AddComponent<RectTransform>();
            bottomBarRt.anchorMin = new Vector2(0f, 0f);
            bottomBarRt.anchorMax = new Vector2(1f, 0f);
            bottomBarRt.pivot = new Vector2(0.5f, 0f);
            bottomBarRt.offsetMin = Vector2.zero;
            bottomBarRt.offsetMax = new Vector2(0f, 196f);
            var bottomBarImg = bottomBarGo.AddComponent<Image>();
            bottomBarImg.color = new Color(0.039f, 0.059f, 0.071f, 0.88f);
            bottomBarImg.raycastTarget = false;

            // Top-left slide progress pips
            _slidePipsRoot = new GameObject("Cutscene_SlidePips");
            _slidePipsRoot.transform.SetParent(topBarGo.transform, false);
            var pipsRt = _slidePipsRoot.AddComponent<RectTransform>();
            pipsRt.anchorMin = new Vector2(0f, 0.5f);
            pipsRt.anchorMax = new Vector2(0f, 0.5f);
            pipsRt.pivot = new Vector2(0f, 0.5f);
            pipsRt.anchoredPosition = new Vector2(40f, 0f);
            pipsRt.sizeDelta = new Vector2(180f, 20f);

            const int maxPips = 6;
            _slidePips = new Image[maxPips];
            for (int i = 0; i < maxPips; i++)
            {
                var pipGo = new GameObject($"Pip_{i}");
                pipGo.transform.SetParent(_slidePipsRoot.transform, false);
                var pipRt = pipGo.AddComponent<RectTransform>();
                pipRt.anchorMin = new Vector2(0f, 0.5f);
                pipRt.anchorMax = new Vector2(0f, 0.5f);
                pipRt.pivot = new Vector2(0f, 0.5f);
                pipRt.anchoredPosition = new Vector2(i * 28f, 0f);
                pipRt.sizeDelta = new Vector2(16f, 16f);
                var pipImg = pipGo.AddComponent<Image>();
                pipImg.color = PipPendingColor;
                pipImg.raycastTarget = false;
                _slidePips[i] = pipImg;
            }

            // Top-right Hold-Space 2s Skip Widget
            _skipContainer = new GameObject("Cutscene_SkipWidget");
            _skipContainer.transform.SetParent(topBarGo.transform, false);
            var skipRt = _skipContainer.AddComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0.5f);
            skipRt.anchorMax = new Vector2(1f, 0.5f);
            skipRt.pivot = new Vector2(1f, 0.5f);
            skipRt.anchoredPosition = new Vector2(-40f, 0f);
            skipRt.sizeDelta = new Vector2(460f, 40f);
            _skipCanvasGroup = _skipContainer.AddComponent<CanvasGroup>();
            _skipCanvasGroup.alpha = 0.70f;
            _skipCanvasGroup.interactable = false;
            _skipCanvasGroup.blocksRaycasts = false;

            var skipKeyGo = new GameObject("Skip_Keycap");
            skipKeyGo.transform.SetParent(_skipContainer.transform, false);
            var skipKeyRt = skipKeyGo.AddComponent<RectTransform>();
            skipKeyRt.anchorMin = new Vector2(0f, 0.5f);
            skipKeyRt.anchorMax = new Vector2(0f, 0.5f);
            skipKeyRt.pivot = new Vector2(0f, 0.5f);
            skipKeyRt.anchoredPosition = new Vector2(36f, 0f);
            skipKeyRt.sizeDelta = new Vector2(110f, 36f);
            var skipKeyImg = skipKeyGo.AddComponent<Image>();
            ApplySlicedSprite(skipKeyImg, keycapSprite, new Color(0.278f, 0.180f, 0.149f, 0.96f));
            skipKeyImg.raycastTarget = false;

            var skipKeyTxtGo = new GameObject("Skip_KeyText");
            skipKeyTxtGo.transform.SetParent(skipKeyGo.transform, false);
            var skipKeyTxtRt = skipKeyTxtGo.AddComponent<RectTransform>();
            skipKeyTxtRt.anchorMin = Vector2.zero;
            skipKeyTxtRt.anchorMax = Vector2.one;
            skipKeyTxtRt.offsetMin = Vector2.zero;
            skipKeyTxtRt.offsetMax = Vector2.zero;
            var skipKeyTxt = skipKeyTxtGo.AddComponent<Text>();
            skipKeyTxt.font = _fontBold;
            skipKeyTxt.fontSize = 16;
            skipKeyTxt.alignment = TextAnchor.MiddleCenter;
            skipKeyTxt.color = CreamTextColor;
            skipKeyTxt.text = "SPACE";
            skipKeyTxt.raycastTarget = false;
            AddShadow(skipKeyTxtGo);

            var skipLblGo = new GameObject("Skip_Label");
            skipLblGo.transform.SetParent(_skipContainer.transform, false);
            var skipLblRt = skipLblGo.AddComponent<RectTransform>();
            skipLblRt.anchorMin = new Vector2(0f, 0.5f);
            skipLblRt.anchorMax = new Vector2(0f, 0.5f);
            skipLblRt.pivot = new Vector2(0f, 0.5f);
            skipLblRt.anchoredPosition = new Vector2(152f, 0f);
            skipLblRt.sizeDelta = new Vector2(140f, 32f);
            var skipLbl = skipLblGo.AddComponent<Text>();
            skipLbl.font = _fontRegular;
            skipLbl.fontSize = 16;
            skipLbl.alignment = TextAnchor.MiddleRight;
            skipLbl.color = new Color(0.788f, 0.722f, 0.639f, 1f);
            skipLbl.text = "TAHAN LEWATI";
            skipLbl.raycastTarget = false;
            AddShadow(skipLblGo);

            var barFrameGo = new GameObject("Skip_BarFrame");
            barFrameGo.transform.SetParent(_skipContainer.transform, false);
            var barFrameRt = barFrameGo.AddComponent<RectTransform>();
            barFrameRt.anchorMin = new Vector2(1f, 0.5f);
            barFrameRt.anchorMax = new Vector2(1f, 0.5f);
            barFrameRt.pivot = new Vector2(1f, 0.5f);
            barFrameRt.anchoredPosition = Vector2.zero;
            barFrameRt.sizeDelta = new Vector2(160f, 24f);
            var barFrameImg = barFrameGo.AddComponent<Image>();
            ApplySlicedSprite(barFrameImg, barFrameSprite, new Color(0.102f, 0.149f, 0.169f, 0.96f));
            barFrameImg.raycastTarget = false;

            var barFillGo = new GameObject("Skip_BarFill");
            barFillGo.transform.SetParent(barFrameGo.transform, false);
            var barFillRt = barFillGo.AddComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.offsetMin = new Vector2(8f, 6f);
            barFillRt.offsetMax = new Vector2(-8f, -6f);
            _skipFillImage = barFillGo.AddComponent<Image>();
            if (barFillSprite != null)
            {
                _skipFillImage.sprite = barFillSprite;
                _skipFillImage.color = Color.white;
            }
            else
            {
                _skipFillImage.color = new Color(0.969f, 0.635f, 0.325f, 1f);
            }
            _skipFillImage.type = Image.Type.Filled;
            _skipFillImage.fillMethod = Image.FillMethod.Horizontal;
            _skipFillImage.fillAmount = 0f;
            _skipFillImage.raycastTarget = false;

            // Bottom handcrafted 9-sliced Bornean timber plaque
            var plaqueGo = new GameObject("Cutscene_Plaque");
            plaqueGo.transform.SetParent(canvasGo.transform, false);
            var plaqueRt = plaqueGo.AddComponent<RectTransform>();
            plaqueRt.anchorMin = new Vector2(0.5f, 0f);
            plaqueRt.anchorMax = new Vector2(0.5f, 0f);
            plaqueRt.pivot = new Vector2(0.5f, 0f);
            plaqueRt.anchoredPosition = new Vector2(0f, 24f);
            plaqueRt.sizeDelta = new Vector2(1460f, 152f);
            var plaqueImg = plaqueGo.AddComponent<Image>();
            ApplySlicedSprite(plaqueImg, plaqueSprite, new Color(0.102f, 0.149f, 0.169f, 0.96f));
            plaqueImg.raycastTarget = false;

            // Overlapping carved wood header tab
            var tabGo = new GameObject("Cutscene_HeaderTab");
            tabGo.transform.SetParent(plaqueGo.transform, false);
            var tabRt = tabGo.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(0f, 1f);
            tabRt.pivot = new Vector2(0f, 0.5f);
            tabRt.anchoredPosition = new Vector2(44f, 18f);
            tabRt.sizeDelta = new Vector2(560f, 44f);
            _headerTabImage = tabGo.AddComponent<Image>();
            ApplySlicedSprite(_headerTabImage, woodTabSprite, new Color(0.431f, 0.267f, 0.204f, 1f));
            _headerTabImage.raycastTarget = false;

            var hdrGo = new GameObject("Cutscene_Header");
            hdrGo.transform.SetParent(tabGo.transform, false);
            var hdrRt = hdrGo.AddComponent<RectTransform>();
            hdrRt.anchorMin = Vector2.zero;
            hdrRt.anchorMax = Vector2.one;
            hdrRt.offsetMin = new Vector2(24f, 0f);
            hdrRt.offsetMax = new Vector2(-24f, 0f);
            _headerText = hdrGo.AddComponent<Text>();
            _headerText.font = _fontBold;
            _headerText.fontSize = 16;
            _headerText.alignment = TextAnchor.MiddleLeft;
            _headerText.color = HeaderGoldColor;
            _headerText.raycastTarget = false;
            AddShadow(hdrGo);

            // Narration text
            var narGo = new GameObject("Cutscene_Narration");
            narGo.transform.SetParent(plaqueGo.transform, false);
            var narRt = narGo.AddComponent<RectTransform>();
            narRt.anchorMin = Vector2.zero;
            narRt.anchorMax = Vector2.one;
            narRt.offsetMin = new Vector2(48f, 24f);
            narRt.offsetMax = new Vector2(-220f, -34f);
            _narrationText = narGo.AddComponent<Text>();
            _narrationText.font = _fontRegular;
            _narrationText.fontSize = 24;
            _narrationText.lineSpacing = 1.32f;
            _narrationText.alignment = TextAnchor.UpperLeft;
            _narrationText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _narrationText.verticalOverflow = VerticalWrapMode.Overflow;
            _narrationText.color = CreamTextColor;
            _narrationText.raycastTarget = false;
            AddShadow(narGo);

            // Bottom-right advance keycap pill
            _advanceBadge = new GameObject("Cutscene_AdvanceBadge");
            _advanceBadge.transform.SetParent(plaqueGo.transform, false);
            _advanceBadgeRect = _advanceBadge.AddComponent<RectTransform>();
            _advanceBadgeRect.anchorMin = new Vector2(1f, 0f);
            _advanceBadgeRect.anchorMax = new Vector2(1f, 0f);
            _advanceBadgeRect.pivot = new Vector2(1f, 0f);
            _advanceBadgeRect.anchoredPosition = new Vector2(-32f, 24f);
            _advanceBadgeRect.sizeDelta = new Vector2(176f, 40f);
            var advImg = _advanceBadge.AddComponent<Image>();
            ApplySlicedSprite(advImg, keycapSprite, new Color(0.278f, 0.180f, 0.149f, 0.96f));
            advImg.raycastTarget = false;

            var prmGo = new GameObject("Cutscene_Prompt");
            prmGo.transform.SetParent(_advanceBadge.transform, false);
            var prmRt = prmGo.AddComponent<RectTransform>();
            prmRt.anchorMin = Vector2.zero;
            prmRt.anchorMax = Vector2.one;
            prmRt.offsetMin = Vector2.zero;
            prmRt.offsetMax = Vector2.zero;
            _promptText = prmGo.AddComponent<Text>();
            _promptText.font = _fontBold;
            _promptText.fontSize = 16;
            _promptText.alignment = TextAnchor.MiddleCenter;
            _promptText.color = new Color(0.839f, 0.949f, 0.608f, 1f);
            _promptText.text = "▼ LANJUT";
            _promptText.raycastTarget = false;
            AddShadow(prmGo);

            // Fade overlay on top
            var fadeGo = new GameObject("Cutscene_Fade");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fadeRt = fadeGo.AddComponent<RectTransform>();
            fadeRt.anchorMin = Vector2.zero;
            fadeRt.anchorMax = Vector2.one;
            fadeRt.offsetMin = Vector2.zero;
            fadeRt.offsetMax = Vector2.zero;
            _fadeOverlay = fadeGo.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.039f, 0.059f, 0.071f, 1f);
            _fadeOverlay.raycastTarget = false;

            _canvas.gameObject.SetActive(false);
        }

        private static void ApplySlicedSprite(Image img, Sprite sprite, Color fallbackColor)
        {
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        private static void AddShadow(GameObject go)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = PixelShadowColor;
            sh.effectDistance = new Vector2(2f, -2f);
        }

        private void StartSequence(CutsceneSlide[] slides, Action onComplete)
        {
            _slides = slides;
            _onComplete = onComplete;
            _slideIndex = 0;
            _slideElapsed = 0f;
            _charProgress = 0f;
            _fadeAlpha = 1f;
            _fadingOut = false;
            _closingCutscene = false;
            _spaceHoldTime = 0f;
            _spaceWasHeld = false;
            _preTimeScale = Time.timeScale > 0.001f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            IsPlaying = true;

            if (_skipFillImage != null) _skipFillImage.fillAmount = 0f;
            _canvas.gameObject.SetActive(true);
            LoadSlide(_slideIndex);
        }

        private void LoadSlide(int index)
        {
            CutsceneSlide slide = _slides[index];
            _slideElapsed = 0f;
            _charProgress = 0f;
            _lastCharCount = -1;
            _slideRect.localScale = Vector3.one;
            _slideRect.anchoredPosition = Vector2.zero;
            _currentFxMood = slide.FxMood;
            _fxTime = 0f;
            ConfigureFxForMood(slide.FxMood);

            _currentTex = Resources.Load<Texture2D>(slide.ResourcePath);
            if (_currentTex != null)
            {
                _currentTex.filterMode = FilterMode.Point;
                _slideImage.texture = _currentTex;
                _slideImage.color = Color.white;
            }
            else
            {
                _slideImage.texture = null;
                _slideImage.color = new Color(0.09f, 0.12f, 0.14f, 1f);
            }

            _headerText.text = slide.Header ?? "";
            _headerText.color = slide.DropMusicPitch ? HeaderEmberColor : HeaderGoldColor;
            if (_headerTabImage != null)
            {
                _headerTabImage.color = slide.DropMusicPitch ? HeaderTabEmberTint : Color.white;
            }
            _narrationText.text = "";
            if (_advanceBadge != null) _advanceBadge.SetActive(false);
            if (_advanceBadgeRect != null) _advanceBadgeRect.anchoredPosition = new Vector2(-32f, 24f);
            UpdateSlidePips(index);

            if (slide.DropMusicPitch)
            {
                BgmManager.SetCutscenePitch(0.86f);
            }
            else
            {
                BgmManager.SetCutscenePitch(1.0f);
            }
        }

        private void UpdateSlidePips(int activeIndex)
        {
            if (_slidePipsRoot == null || _slidePips == null) return;
            int count = _slides != null ? _slides.Length : 0;
            _slidePipsRoot.SetActive(count > 1);
            if (count <= 1) return;

            for (int i = 0; i < _slidePips.Length; i++)
            {
                var pip = _slidePips[i];
                if (pip == null) continue;
                bool visible = i < count;
                pip.gameObject.SetActive(visible);
                if (!visible) continue;
                pip.color = i < activeIndex ? PipDoneColor : (i == activeIndex ? PipActiveColor : PipPendingColor);
            }
        }

        private void Update()
        {
            if (!IsPlaying || _slides == null) return;
            float dt = Time.unscaledDeltaTime;

            // Fade transitions
            if (_fadingOut)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 1f, dt / FadeDuration);
                _fadeOverlay.color = new Color(0.05f, 0.07f, 0.08f, _fadeAlpha);
                if (_fadeAlpha >= 0.995f)
                {
                    if (_closingCutscene || _slideIndex + 1 >= _slides.Length)
                    {
                        FinishCutscene();
                    }
                    else
                    {
                        _slideIndex++;
                        LoadSlide(_slideIndex);
                        _fadingOut = false;
                    }
                }
                return;
            }

            if (_fadeAlpha > 0f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, dt / FadeDuration);
                _fadeOverlay.color = new Color(0.05f, 0.07f, 0.08f, _fadeAlpha);
            }

            CutsceneSlide slide = _slides[_slideIndex];
            _slideElapsed += dt;

            // Dynamic mood-aware Ken Burns camera motion
            float zoomT = Mathf.Clamp01(_slideElapsed / Mathf.Max(1f, slide.HoldDuration));
            float scale;
            Vector2 camOffset = Vector2.zero;
            switch (_currentFxMood)
            {
                case CutsceneFxMood.FieryVow:
                    scale = Mathf.Lerp(1.00f, 1.11f, zoomT);
                    camOffset.y = Mathf.Lerp(0f, -10f, zoomT);
                    break;
                case CutsceneFxMood.WildfireChase:
                    scale = Mathf.Lerp(1.02f, 1.09f, zoomT);
                    camOffset.x = Mathf.Sin(_fxTime * 37f) * 3.0f;
                    camOffset.y = Mathf.Cos(_fxTime * 43f) * 2.5f;
                    break;
                case CutsceneFxMood.MineTeaser:
                    scale = Mathf.Lerp(1.08f, 1.01f, zoomT);
                    break;
                default:
                    scale = Mathf.Lerp(1.00f, 1.06f, zoomT);
                    camOffset.x = Mathf.Lerp(-12f, 12f, zoomT);
                    break;
            }
            _slideRect.localScale = new Vector3(scale, scale, 1f);
            _slideRect.anchoredPosition = camOffset;
            UpdateSlideFx(_currentFxMood, dt);

            // Typewriter reveal (zero-GC: update string only when char count advances)
            string fullNar = slide.Narration ?? "";
            bool typing = _charProgress < fullNar.Length;
            if (typing)
            {
                _charProgress = Mathf.Min(fullNar.Length, _charProgress + dt * TypewriterSpeed);
                int charCount = Mathf.FloorToInt(_charProgress);
                if (charCount != _lastCharCount)
                {
                    _lastCharCount = charCount;
                    _narrationText.text = fullNar.Substring(0, charCount);
                }
            }
            if (_advanceBadge != null)
            {
                if (_advanceBadge.activeSelf == typing) _advanceBadge.SetActive(!typing);
                if (!typing && _advanceBadgeRect != null)
                {
                    float bobY = Mathf.Round(Mathf.Sin(Time.unscaledTime * 5.5f) * 3f);
                    _advanceBadgeRect.anchoredPosition = new Vector2(-32f, 24f + bobY);
                }
            }

            // Hold [SPACE] 2s to Skip
            bool spaceHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            if (_skipCanvasGroup != null)
            {
                _skipCanvasGroup.alpha = Mathf.MoveTowards(_skipCanvasGroup.alpha, spaceHeld ? 1.0f : 0.70f, dt * 4f);
            }
            bool shortSpaceTap = false;
            if (spaceHeld)
            {
                _spaceWasHeld = true;
                _spaceHoldTime += dt;
                if (_skipFillImage != null) _skipFillImage.fillAmount = Mathf.Clamp01(_spaceHoldTime / SkipHoldDuration);
                if (_spaceHoldTime >= SkipHoldDuration)
                {
                    _closingCutscene = true;
                    _fadingOut = true;
                    GameJuice.Play(SfxId.UiClick, 0.72f, 0.02f);
                    return;
                }
            }
            else
            {
                if (_spaceWasHeld)
                {
                    if (_spaceHoldTime < TapReleaseThreshold) shortSpaceTap = true;
                    _spaceWasHeld = false;
                }
                _spaceHoldTime = Mathf.MoveTowards(_spaceHoldTime, 0f, dt * 4f);
                if (_skipFillImage != null) _skipFillImage.fillAmount = Mathf.Clamp01(_spaceHoldTime / SkipHoldDuration);
            }

            // Advance on short Space tap, Enter, E, or Left Click
            bool advance = shortSpaceTap
                || (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

            if (advance)
            {
                if (typing)
                {
                    _charProgress = fullNar.Length;
                    _lastCharCount = fullNar.Length;
                    _narrationText.text = fullNar;
                }
                else
                {
                    _fadingOut = true;
                    GameJuice.Play(SfxId.UiClick, 0.65f, 0.02f);
                }
            }
        }

        private void FinishCutscene()
        {
            IsPlaying = false;
            _slides = null;
            _canvas.gameObject.SetActive(false);
            BgmManager.SetCutscenePitch(1.0f);
            Time.timeScale = _preTimeScale;
            Action cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }
    }
}
