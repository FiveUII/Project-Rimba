using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Persistent dual-channel Jungle/Breakcore BGM controller with seamless scene crossfades,
    /// pause/tutorial ducking, Boss phase intensity ramp, and PlayerPrefs persistence.
    /// </summary>
    public class BgmManager : MonoBehaviour
    {
        public const string MusicPrefKey = "ProjectRimba_MusicEnabled";
        public const string MusicVolumePrefKey = "ProjectRimba_MusicVolume";
        private const string BgmResourcePrefix = "Audio/BGM/";

        public static event Action<bool> OnMusicEnabledChanged;
        private static float _musicVolume = -1f;

        public static float MusicVolume
        {
            get
            {
                if (_musicVolume < 0f)
                {
                    float fallback = PlayerPrefs.GetInt(MusicPrefKey, 1) == 1 ? 1f : 0f;
                    _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, fallback));
                }
                return _musicVolume;
            }
        }

        public static void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumePrefKey, _musicVolume);
            SetMusicEnabled(_musicVolume > 0.01f);
        }

        public static float CycleMusicVolume()
        {
            float cur = MusicVolume;
            float next = cur > 0.85f ? 0.75f
                       : (cur > 0.60f ? 0.50f
                       : (cur > 0.35f ? 0.25f
                       : (cur > 0.10f ? 0.0f : 1.0f)));
            SetMusicVolume(next);
            return next;
        }

        public static bool IsMusicEnabled
        {
            get => _instance != null ? _instance._musicEnabled : PlayerPrefs.GetInt(MusicPrefKey, 1) == 1;
        }

        private static BgmManager _instance;

        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(8);
        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private bool _usingA = true;
        private string _currentClipKey = "";
        private float _fadeA;
        private float _fadeB;
        private float _fadeDuration = 0.75f;
        private float _targetVolume = 0.44f;
        private float _smoothedVolume;
        private float _targetPitch = 1.0f;
        private float _currentPitch = 1.0f;
        private float _duckMultiplier = 1.0f;
        private bool _musicEnabled = true;
        private bool _fadedOutForVictory;
        private bool _pausedByMenu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            OnMusicEnabledChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnLoad()
        {
            _musicVolume = -1f;
            var inst = EnsureInstance();
            if (inst != null && string.IsNullOrEmpty(inst._currentClipKey))
            {
                inst.ApplySceneTheme(SceneManager.GetActiveScene().name);
            }
        }

        private static BgmManager EnsureInstance()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("BgmManager_Runtime");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BgmManager>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _musicEnabled = PlayerPrefs.GetInt(MusicPrefKey, 1) == 1;

            _sourceA = CreateChannel("BGM_ChA");
            _sourceB = CreateChannel("BGM_ChB");
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this) _instance = null;
        }

        private AudioSource CreateChannel(string childName)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.volume = 0f;
            return src;
        }

        public static void SetMusicEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(MusicPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            var inst = EnsureInstance();
            if (inst != null)
            {
                inst._musicEnabled = enabled;
                if (enabled && !StageFlowManager.IsPaused)
                {
                    if (inst.ActiveSource != null && inst.ActiveSource.clip != null && !inst.ActiveSource.isPlaying)
                    {
                        inst.ActiveSource.UnPause();
                        if (!inst.ActiveSource.isPlaying) inst.ActiveSource.Play();
                    }
                }
            }
            OnMusicEnabledChanged?.Invoke(enabled);
        }

        public static bool ToggleMusic()
        {
            bool next = !IsMusicEnabled;
            SetMusicEnabled(next);
            return next;
        }

        public static void PlayBossTheme()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = false;
            inst.CrossfadeTo("bgm_stage1_3_boss", volume: 0.48f, pitch: 1.0f, fadeDuration: 0.45f);
        }

        public static void SetBossPhaseIntensity(int phase)
        {
            var inst = EnsureInstance();
            if (inst == null || inst._currentClipKey != "bgm_stage1_3_boss") return;
            if (phase >= 3)
            {
                inst._targetPitch = 1.055f;
                inst._targetVolume = 0.53f;
            }
            else
            {
                inst._targetPitch = 1.0f;
                inst._targetVolume = 0.48f;
            }
        }

        public static void StopBossThemeToChase()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = false;
            inst.CrossfadeTo("bgm_stage1_3_chase", volume: 0.46f, pitch: 1.0f, fadeDuration: 0.60f);
        }

        public static void FadeOutForVictory()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = true;
            inst._fadeDuration = 1.2f;
        }

        public static void PlayDefeatTheme()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = false;
            inst.CrossfadeTo("bgm_defeat", volume: 0.44f, pitch: 1.0f, fadeDuration: 0.50f);
        }

        public static void PlayStageClearTheme()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = false;
            inst.CrossfadeTo("bgm_stage_clear", volume: 0.46f, pitch: 1.0f, fadeDuration: 0.35f);
        }

        public static void RestoreCurrentSceneTheme()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst.ApplySceneTheme(SceneManager.GetActiveScene().name);
        }

        public static void SetCutscenePitch(float pitch)
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._targetPitch = pitch;
        }

        public static void PlayCutsceneIntroTheme()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = false;
            inst._targetPitch = 1.0f;
            inst.CrossfadeTo("bgm_cutscene_intro", volume: 0.45f, pitch: 1.0f, fadeDuration: 0.50f);
        }

        public static void PlayCutsceneEndingTheme()
        {
            var inst = EnsureInstance();
            if (inst == null) return;
            inst._fadedOutForVictory = false;
            inst._targetPitch = 1.0f;
            inst.CrossfadeTo("bgm_cutscene_ending", volume: 0.46f, pitch: 1.0f, fadeDuration: 0.55f);
        }

        private AudioSource ActiveSource => _usingA ? _sourceA : _sourceB;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplySceneTheme(scene.name);
        }

        private void ApplySceneTheme(string sceneName)
        {
            _fadedOutForVictory = false;
            _pausedByMenu = false;
            switch (sceneName)
            {
                case "MainMenu":
                    CrossfadeTo("bgm_lobby", volume: 0.44f, pitch: 1.0f, fadeDuration: 0.75f);
                    break;
                case "Stage_0_Tutorial":
                    CrossfadeTo("bgm_stage1_1", volume: 0.38f, pitch: 1.0f, fadeDuration: 0.75f);
                    break;
                case "Stage_1_1":
                    CrossfadeTo("bgm_stage1_1", volume: 0.44f, pitch: 1.0f, fadeDuration: 0.75f);
                    break;
                case "Stage_1_2":
                    CrossfadeTo("bgm_stage1_2", volume: 0.46f, pitch: 1.0f, fadeDuration: 0.75f);
                    break;
                case "Stage_1_3_Boss":
                    CrossfadeTo("bgm_stage1_3_chase", volume: 0.46f, pitch: 1.0f, fadeDuration: 0.75f);
                    break;
                default:
                    Debug.LogWarning($"[BgmManager] Unmapped scene '{sceneName}' — keeping current BGM.");
                    break;
            }
        }

        private void CrossfadeTo(string clipKey, float volume, float pitch, float fadeDuration)
        {
            _targetVolume = volume;
            _targetPitch = pitch;
            _fadeDuration = Mathf.Max(0.1f, fadeDuration);

            if (_currentClipKey == clipKey && ActiveSource != null && ActiveSource.clip != null)
            {
                if (_musicEnabled && !StageFlowManager.IsPaused && !ActiveSource.isPlaying) ActiveSource.Play();
                return;
            }

            AudioClip clip = LoadClip(clipKey);
            if (clip == null)
            {
                Debug.LogWarning($"[BgmManager] Missing AudioClip at Resources/{BgmResourcePrefix}{clipKey}");
                return;
            }

            _currentClipKey = clipKey;
            _currentPitch = pitch;
            _usingA = !_usingA;
            if (_usingA) _fadeA = 0f; else _fadeB = 0f;

            AudioSource next = ActiveSource;
            next.Stop();
            next.clip = clip;
            next.time = 0f;
            next.pitch = pitch;
            next.volume = 0f;
            if (_musicEnabled && !StageFlowManager.IsPaused) next.Play();
            Debug.Log($"[BgmManager] Playing '{clipKey}' (scene: {SceneManager.GetActiveScene().name}, dur: {clip.length:F1}s)");
        }

        private AudioClip LoadClip(string clipKey)
        {
            if (_clipCache.TryGetValue(clipKey, out var cached) && cached != null) return cached;
            AudioClip loaded = Resources.Load<AudioClip>(BgmResourcePrefix + clipKey);
            if (loaded != null) _clipCache[clipKey] = loaded;
            return loaded;
        }

        private void Update()
        {
            bool menuPaused = StageFlowManager.IsPaused;
            if (menuPaused)
            {
                if (!_pausedByMenu)
                {
                    _pausedByMenu = true;
                    if (_sourceA != null && _sourceA.isPlaying) _sourceA.Pause();
                    if (_sourceB != null && _sourceB.isPlaying) _sourceB.Pause();
                }
                return;
            }
            if (_pausedByMenu)
            {
                _pausedByMenu = false;
                if (_musicEnabled && !_fadedOutForVictory)
                {
                    ResumeSource(ActiveSource);
                    float secFade = _usingA ? _fadeB : _fadeA;
                    if (secFade > 0.001f) ResumeSource(_usingA ? _sourceB : _sourceA);
                }
            }

            float dt = Time.unscaledDeltaTime;
            float fadeStep = dt / Mathf.Max(0.1f, _fadeDuration);

            _fadeA = Mathf.MoveTowards(_fadeA, _usingA ? 1f : 0f, fadeStep);
            _fadeB = Mathf.MoveTowards(_fadeB, _usingA ? 0f : 1f, fadeStep);

            bool shouldDuck = TutorialZone.IsModalBlockingInput || ProjectRimba.UI.HudController.IsDialogueActive;
            _duckMultiplier = Mathf.MoveTowards(_duckMultiplier, shouldDuck ? 0.38f : 1.0f, dt * 4.5f);

            float goalVol = (_musicEnabled && !_fadedOutForVictory) ? _targetVolume * MusicVolume : 0f;
            _smoothedVolume = Mathf.MoveTowards(_smoothedVolume, goalVol, dt * (_fadedOutForVictory ? 0.45f : 1.2f));
            _currentPitch = Mathf.MoveTowards(_currentPitch, _targetPitch, dt * 0.45f);

            float master = _smoothedVolume * _duckMultiplier;
            if (_sourceA != null)
            {
                _sourceA.pitch = _currentPitch;
                _sourceA.volume = _fadeA * master;
                if ((!_usingA && _fadeA <= 0.001f || (!_musicEnabled && master <= 0.001f)) && _sourceA.isPlaying)
                {
                    if (!_musicEnabled) _sourceA.Pause(); else _sourceA.Stop();
                }
            }
            if (_sourceB != null)
            {
                _sourceB.pitch = _currentPitch;
                _sourceB.volume = _fadeB * master;
                if ((_usingA && _fadeB <= 0.001f || (!_musicEnabled && master <= 0.001f)) && _sourceB.isPlaying)
                {
                    if (!_musicEnabled) _sourceB.Pause(); else _sourceB.Stop();
                }
            }
        }

        private static void ResumeSource(AudioSource src)
        {
            if (src == null || src.clip == null) return;
            src.UnPause();
            if (!src.isPlaying) src.Play();
        }
    }
}
