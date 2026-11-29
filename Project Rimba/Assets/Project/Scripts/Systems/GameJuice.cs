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
        KoBoom
    }

    /// <summary>
    /// Zero-GC procedural SFX synthesizer and pooled particle burst helper.
    /// </summary>
    public class GameJuice : MonoBehaviour
    {
        private static GameJuice _instance;
        private readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>(12);
        private AudioSource _audio;
        private ParticleSystem _ps;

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

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            BuildParticleSystem();
            BuildAllClips();
        }

        public static void Play(SfxId id, float volume = 0.65f, float pitchJitter = 0.08f)
        {
            var inst = EnsureInstance();
            if (inst == null || inst._audio == null) return;
            if (!inst._clips.TryGetValue(id, out var clip) || clip == null) return;

            inst._audio.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            inst._audio.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public static void Burst(Vector3 pos, Color color, int count = 10, float speed = 5.5f, float size = 0.16f)
        {
            var inst = EnsureInstance();
            if (inst == null || inst._ps == null) return;

            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(speed * 0.35f, speed);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + speed * 0.25f, 0f),
                    startColor = color,
                    startSize = Random.Range(size * 0.7f, size * 1.3f),
                    startLifetime = Random.Range(0.18f, 0.32f)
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
            _clips[SfxId.Jump] = MakeToneClip("sfx_jump", 0.12f, 220f, 480f, 0.15f, 0f);
            _clips[SfxId.Land] = MakeToneClip("sfx_land", 0.08f, 130f, 55f, 0.45f, 0.25f);
            _clips[SfxId.Charge] = MakeToneClip("sfx_charge", 0.16f, 180f, 95f, 0.35f, 0.3f);
            _clips[SfxId.Swing] = MakeToneClip("sfx_swing", 0.11f, 440f, 160f, 0.45f, 0.2f);
            _clips[SfxId.Hit] = MakeToneClip("sfx_hit", 0.11f, 260f, 75f, 0.5f, 0.55f);
            _clips[SfxId.Pogo] = MakeToneClip("sfx_pogo", 0.14f, 420f, 920f, 0.1f, 0f);
            _clips[SfxId.Grapple] = MakeToneClip("sfx_grapple", 0.10f, 340f, 640f, 0.25f, 0.15f);
            _clips[SfxId.WoodBreak] = MakeToneClip("sfx_wood", 0.18f, 210f, 65f, 0.7f, 0.4f);
            _clips[SfxId.Hurt] = MakeToneClip("sfx_hurt", 0.20f, 220f, 90f, 0.4f, 0.65f);
            _clips[SfxId.KoBoom] = MakeToneClip("sfx_ko", 0.24f, 170f, 48f, 0.45f, 0.55f);
            _clips[SfxId.Chime] = MakeChimeClip();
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
