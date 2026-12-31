using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRimba.Systems
{
    public enum SfxId
    {
        Jump,
        Land,
        Charge,
        Swing,
        Hit,
        Pogo,
        Grapple,
        WoodBreak,
        Hurt,
        Chime,
        KoBoom,
        OuStep,
        OuClimb,
        OuJump,
        OuDoubleJump,
        OuLand,
        OuDash,
        OuSwipe,
        OuSwipeHeavy,
        OuHit,
        OuHitHeavy,
        OuPogo,
        OuGrapple,
        OuRoar,
        OuHeal,
        OuHurt,
        OuDeath,
        EnAxeSwing,
        EnAxeThrow,
        EnParryMetal,
        EnTorchThrow,
        EnParryFire,
        EnSawRev,
        EnSawRush,
        EnSawStall,
        EnKo,
        BossIntro,
        BossBackstep,
        BossJetCharge,
        BossJetBlast,
        BossCanAlert,
        BossCanExplode,
        BossPhaseRoar,
        BossStagger,
        BossDefeat,
        EnvWoodBreak,
        EnvBridgeCreak,
        EnvBridgeCollapse,
        EnvLogCrash,
        EnvGateSlam,
        EnvCageRescue,
        EnvCheckpoint,
        EnvCrateReward,
        EnvFireHit,
        EnvSawHum,
        UiClick,
        UiBack,
        UiStageClear
    }

    /// <summary>
    /// Zero-GC SFX bank (Resources WAV variants + procedural fallbacks), round-robin audio pool, and pooled particle burst helper.
    /// </summary>
    public class GameJuice : MonoBehaviour
    {
        private const string OrangutanSfxResourcePath = "Audio/SFX/Orangutan";
        private const string EnemySfxResourcePath = "Audio/SFX/Enemy";
        private const string EnvironmentSfxResourcePath = "Audio/SFX/Environment";
        private const int AudioPoolSize = 6;

        private static GameJuice _instance;
        private readonly Dictionary<SfxId, AudioClip[]> _clips = new Dictionary<SfxId, AudioClip[]>(64);
        private readonly Dictionary<SfxId, int> _lastVariant = new Dictionary<SfxId, int>(64);
        private AudioSource[] _audioPool;
        private int _audioPoolIndex;
        private ParticleSystem _ps;

        private static readonly Dictionary<string, SfxId> OrangutanClipPrefixMap = new Dictionary<string, SfxId>(16)
        {
            { "ou_step", SfxId.OuStep },
            { "ou_climb", SfxId.OuClimb },
            { "ou_jump", SfxId.OuJump },
            { "ou_double_jump", SfxId.OuDoubleJump },
            { "ou_land", SfxId.OuLand },
            { "ou_dash", SfxId.OuDash },
            { "ou_swipe", SfxId.OuSwipe },
            { "ou_swipe_heavy", SfxId.OuSwipeHeavy },
            { "ou_hit", SfxId.OuHit },
            { "ou_hit_heavy", SfxId.OuHitHeavy },
            { "ou_pogo", SfxId.OuPogo },
            { "ou_grapple", SfxId.OuGrapple },
            { "ou_roar", SfxId.OuRoar },
            { "ou_heal", SfxId.OuHeal },
            { "ou_hurt", SfxId.OuHurt },
            { "ou_death", SfxId.OuDeath }
        };

        private static readonly Dictionary<string, SfxId> EnemyClipPrefixMap = new Dictionary<string, SfxId>(18)
        {
            { "en_axe_swing", SfxId.EnAxeSwing },
            { "en_axe_throw", SfxId.EnAxeThrow },
            { "en_parry_metal", SfxId.EnParryMetal },
            { "en_torch_throw", SfxId.EnTorchThrow },
            { "en_parry_fire", SfxId.EnParryFire },
            { "en_saw_rev", SfxId.EnSawRev },
            { "en_saw_rush", SfxId.EnSawRush },
            { "en_saw_stall", SfxId.EnSawStall },
            { "en_ko", SfxId.EnKo },
            { "boss_intro", SfxId.BossIntro },
            { "boss_backstep", SfxId.BossBackstep },
            { "boss_jet_charge", SfxId.BossJetCharge },
            { "boss_jet_blast", SfxId.BossJetBlast },
            { "boss_can_alert", SfxId.BossCanAlert },
            { "boss_can_explode", SfxId.BossCanExplode },
            { "boss_phase_roar", SfxId.BossPhaseRoar },
            { "boss_stagger", SfxId.BossStagger },
            { "boss_defeat", SfxId.BossDefeat }
        };

        private static readonly Dictionary<string, SfxId> EnvironmentClipPrefixMap = new Dictionary<string, SfxId>(13)
        {
            { "env_wood_break", SfxId.EnvWoodBreak },
            { "env_bridge_creak", SfxId.EnvBridgeCreak },
            { "env_bridge_collapse", SfxId.EnvBridgeCollapse },
            { "env_log_crash", SfxId.EnvLogCrash },
            { "env_gate_slam", SfxId.EnvGateSlam },
            { "env_cage_rescue", SfxId.EnvCageRescue },
            { "env_checkpoint", SfxId.EnvCheckpoint },
            { "env_crate_reward", SfxId.EnvCrateReward },
            { "env_fire_hit", SfxId.EnvFireHit },
            { "env_saw_hum", SfxId.EnvSawHum },
            { "ui_click", SfxId.UiClick },
            { "ui_back", SfxId.UiBack },
            { "ui_stage_clear", SfxId.UiStageClear }
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        private static GameJuice EnsureInstance()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("GameJuice_Runtime");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GameJuice>();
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

            _audioPool = new AudioSource[AudioPoolSize];
            for (int i = 0; i < AudioPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _audioPool[i] = src;
            }

            BuildParticleSystem();
            BuildAllClips();
        }

        public const string SfxVolumePrefKey = "ProjectRimba_SfxVolume";
        private static float _sfxVolume = -1f;

        public static float SfxVolume
        {
            get
            {
                if (_sfxVolume < 0f)
                {
                    _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 1f));
                }
                return _sfxVolume;
            }
        }

        public static void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolume);
            PlayerPrefs.Save();
        }

        public static float CycleSfxVolume()
        {
            float cur = SfxVolume;
            float next = cur > 0.85f ? 0.75f
                       : (cur > 0.60f ? 0.50f
                       : (cur > 0.35f ? 0.25f
                       : (cur > 0.10f ? 0.0f : 1.0f)));
            SetSfxVolume(next);
            return next;
        }

        public static void Play(SfxId id, float volume = 0.65f, float pitchJitter = 0.08f)
        {
            float master = SfxVolume;
            if (master <= 0.001f) return;
            var inst = EnsureInstance();
            if (inst == null || inst._audioPool == null || inst._audioPool.Length == 0) return;
            if (!inst._clips.TryGetValue(id, out var variants) || variants == null || variants.Length == 0) return;

            int idx = 0;
            if (variants.Length > 1)
            {
                int prev = inst._lastVariant.TryGetValue(id, out int last) ? last : -1;
                idx = UnityEngine.Random.Range(0, variants.Length);
                if (idx == prev)
                {
                    idx = (idx + UnityEngine.Random.Range(1, variants.Length)) % variants.Length;
                }
                inst._lastVariant[id] = idx;
            }

            AudioClip clip = variants[idx];
            if (clip == null) return;

            AudioSource src = inst._audioPool[inst._audioPoolIndex];
            inst._audioPoolIndex = (inst._audioPoolIndex + 1) % inst._audioPool.Length;
            src.pitch = pitchJitter > 0f ? 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter) : 1f;
            src.PlayOneShot(clip, Mathf.Clamp01(volume * master));
        }

        public static int GetLoadedVariantCount(SfxId id)
        {
            var inst = EnsureInstance();
            if (inst == null || !inst._clips.TryGetValue(id, out var variants) || variants == null) return 0;
            return variants.Length;
        }

        public static AudioClip GetClip(SfxId id)
        {
            var inst = EnsureInstance();
            if (inst == null || !inst._clips.TryGetValue(id, out var variants) || variants == null || variants.Length == 0)
            {
                return null;
            }
            return variants[0];
        }

        public static void Burst(Vector3 pos, Color color, int count = 10, float speed = 5.5f, float size = 0.16f)
        {
            var inst = EnsureInstance();
            if (inst == null || inst._ps == null) return;

            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(speed * 0.35f, speed);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + speed * 0.25f, 0f),
                    startColor = color,
                    startSize = UnityEngine.Random.Range(size * 0.7f, size * 1.3f),
                    startLifetime = UnityEngine.Random.Range(0.18f, 0.32f)
                };
                inst._ps.Emit(ep, 1);
            }
        }

        private void BuildParticleSystem()
        {
            _ps = gameObject.AddComponent<ParticleSystem>();
            var main = _ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.8f;
            main.maxParticles = 256;
            main.startLifetime = 0.28f;

            var emission = _ps.emission;
            emission.enabled = false;

            var sol = _ps.sizeOverLifetime;
            sol.enabled = true;
            var curve = new AnimationCurve();
            curve.AddKey(0f, 1f);
            curve.AddKey(1f, 0f);
            sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var psr = GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var white = new Color32(255, 255, 255, 255);
                tex.SetPixels32(new[] { white, white, white, white });
                tex.Apply();
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.mainTexture = tex;
                psr.material = mat;
                psr.sortingOrder = 14;
            }
        }

        private void BuildAllClips()
        {
            _clips[SfxId.Jump] = new[] { MakeToneClip("sfx_jump", 0.12f, 220f, 480f, 0.15f, 0f) };
            _clips[SfxId.Land] = new[] { MakeToneClip("sfx_land", 0.08f, 130f, 55f, 0.45f, 0.25f) };
            _clips[SfxId.Charge] = new[] { MakeToneClip("sfx_charge", 0.16f, 180f, 95f, 0.35f, 0.3f) };
            _clips[SfxId.Swing] = new[] { MakeToneClip("sfx_swing", 0.11f, 440f, 160f, 0.45f, 0.2f) };
            _clips[SfxId.Hit] = new[] { MakeToneClip("sfx_hit", 0.11f, 260f, 75f, 0.5f, 0.55f) };
            _clips[SfxId.Pogo] = new[] { MakeToneClip("sfx_pogo", 0.14f, 420f, 920f, 0.1f, 0f) };
            _clips[SfxId.Grapple] = new[] { MakeToneClip("sfx_grapple", 0.10f, 340f, 640f, 0.25f, 0.15f) };
            _clips[SfxId.WoodBreak] = new[] { MakeToneClip("sfx_wood", 0.18f, 210f, 65f, 0.7f, 0.4f) };
            _clips[SfxId.Hurt] = new[] { MakeToneClip("sfx_hurt", 0.20f, 220f, 90f, 0.4f, 0.65f) };
            _clips[SfxId.KoBoom] = new[] { MakeToneClip("sfx_ko", 0.24f, 170f, 48f, 0.45f, 0.55f) };
            _clips[SfxId.Chime] = new[] { MakeChimeClip() };

            // Fallbacks if Resources fail to load
            _clips[SfxId.OuStep] = _clips[SfxId.Land];
            _clips[SfxId.OuClimb] = _clips[SfxId.Land];
            _clips[SfxId.OuJump] = _clips[SfxId.Jump];
            _clips[SfxId.OuDoubleJump] = _clips[SfxId.Jump];
            _clips[SfxId.OuLand] = _clips[SfxId.Land];
            _clips[SfxId.OuDash] = _clips[SfxId.Charge];
            _clips[SfxId.OuSwipe] = _clips[SfxId.Swing];
            _clips[SfxId.OuSwipeHeavy] = _clips[SfxId.Swing];
            _clips[SfxId.OuHit] = _clips[SfxId.Hit];
            _clips[SfxId.OuHitHeavy] = _clips[SfxId.KoBoom];
            _clips[SfxId.OuPogo] = _clips[SfxId.Pogo];
            _clips[SfxId.OuGrapple] = _clips[SfxId.Grapple];
            _clips[SfxId.OuRoar] = _clips[SfxId.KoBoom];
            _clips[SfxId.OuHeal] = _clips[SfxId.Chime];
            _clips[SfxId.OuHurt] = _clips[SfxId.Hurt];
            _clips[SfxId.OuDeath] = _clips[SfxId.KoBoom];

            _clips[SfxId.EnAxeSwing] = _clips[SfxId.Swing];
            _clips[SfxId.EnAxeThrow] = _clips[SfxId.Swing];
            _clips[SfxId.EnParryMetal] = _clips[SfxId.Pogo];
            _clips[SfxId.EnTorchThrow] = _clips[SfxId.Swing];
            _clips[SfxId.EnParryFire] = _clips[SfxId.Pogo];
            _clips[SfxId.EnSawRev] = _clips[SfxId.Charge];
            _clips[SfxId.EnSawRush] = _clips[SfxId.Charge];
            _clips[SfxId.EnSawStall] = _clips[SfxId.WoodBreak];
            _clips[SfxId.EnKo] = _clips[SfxId.KoBoom];
            _clips[SfxId.BossIntro] = _clips[SfxId.Charge];
            _clips[SfxId.BossBackstep] = _clips[SfxId.Jump];
            _clips[SfxId.BossJetCharge] = _clips[SfxId.Charge];
            _clips[SfxId.BossJetBlast] = _clips[SfxId.KoBoom];
            _clips[SfxId.BossCanAlert] = _clips[SfxId.Chime];
            _clips[SfxId.BossCanExplode] = _clips[SfxId.KoBoom];
            _clips[SfxId.BossPhaseRoar] = _clips[SfxId.KoBoom];
            _clips[SfxId.BossStagger] = _clips[SfxId.KoBoom];
            _clips[SfxId.BossDefeat] = _clips[SfxId.KoBoom];

            _clips[SfxId.EnvWoodBreak] = _clips[SfxId.WoodBreak];
            _clips[SfxId.EnvBridgeCreak] = _clips[SfxId.WoodBreak];
            _clips[SfxId.EnvBridgeCollapse] = _clips[SfxId.WoodBreak];
            _clips[SfxId.EnvLogCrash] = _clips[SfxId.KoBoom];
            _clips[SfxId.EnvGateSlam] = _clips[SfxId.WoodBreak];
            _clips[SfxId.EnvCageRescue] = _clips[SfxId.Chime];
            _clips[SfxId.EnvCheckpoint] = _clips[SfxId.Chime];
            _clips[SfxId.EnvCrateReward] = _clips[SfxId.Chime];
            _clips[SfxId.EnvFireHit] = _clips[SfxId.KoBoom];
            _clips[SfxId.EnvSawHum] = _clips[SfxId.Charge];
            _clips[SfxId.UiClick] = _clips[SfxId.Chime];
            _clips[SfxId.UiBack] = _clips[SfxId.Chime];
            _clips[SfxId.UiStageClear] = _clips[SfxId.Chime];

            LoadResourceSfxBank(OrangutanSfxResourcePath, OrangutanClipPrefixMap);
            LoadResourceSfxBank(EnemySfxResourcePath, EnemyClipPrefixMap);
            LoadResourceSfxBank(EnvironmentSfxResourcePath, EnvironmentClipPrefixMap);
        }

        private void LoadResourceSfxBank(string resourcePath, Dictionary<string, SfxId> prefixMap)
        {
            AudioClip[] loaded = Resources.LoadAll<AudioClip>(resourcePath);
            if (loaded == null || loaded.Length == 0) return;

            var grouped = new Dictionary<SfxId, List<AudioClip>>(prefixMap.Count);
            for (int i = 0; i < loaded.Length; i++)
            {
                AudioClip clip = loaded[i];
                if (clip == null) continue;
                int sep = clip.name.LastIndexOf('_');
                if (sep <= 0) continue;

                string prefix = clip.name.Substring(0, sep);
                if (!prefixMap.TryGetValue(prefix, out SfxId id)) continue;

                if (!grouped.TryGetValue(id, out var list))
                {
                    list = new List<AudioClip>(5);
                    grouped[id] = list;
                }
                list.Add(clip);
            }

            foreach (var kv in grouped)
            {
                kv.Value.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
                _clips[kv.Key] = kv.Value.ToArray();
            }
        }

        private static AudioClip MakeToneClip(string name, float duration, float fStart, float fEnd, float noiseMix, float grit)
        {
            const int sr = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            var data = new float[samples];
            float phase = 0f;
            float seed = 0.37f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += freq / sr;
                float osc = Mathf.Sin(phase * Mathf.PI * 2f);
                if (grit > 0f) osc = Mathf.Lerp(osc, Mathf.Sign(osc), grit);

                seed = (seed * 19.73f + 0.618f) % 1f;
                float noise = seed * 2f - 1f;
                float env = (1f - t) * (1f - t);
                data[i] = Mathf.Lerp(osc, noise, noiseMix) * env * 0.45f;
            }

            var clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeChimeClip()
        {
            const int sr = 22050;
            float duration = 0.36f;
            int samples = Mathf.RoundToInt(sr * duration);
            var data = new float[samples];
            float[] notes = { 523.25f, 659.25f, 783.99f };
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                int idx = Mathf.Clamp((int)(t * notes.Length), 0, notes.Length - 1);
                phase += notes[idx] / sr;
                float env = Mathf.Sin(Mathf.Clamp01(t * 14f) * Mathf.PI * 0.5f) * (1f - t * 0.85f);
                data[i] = Mathf.Sin(phase * Mathf.PI * 2f) * env * 0.4f;
            }

            var clip = AudioClip.Create("sfx_chime", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
