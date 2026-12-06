using UnityEngine;
using ProjectRimba.Systems;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Charred grapple point that overheats and inflicts Burn if held past maxHoldDuration.
    /// </summary>
    public class BurningBranch : MonoBehaviour
    {
        [SerializeField] private float maxHoldDuration = 1.5f;
        [SerializeField] private SpriteRenderer emberGlowRenderer;

        public float MaxHoldDuration => maxHoldDuration;

        private Vector3 _glowOrigin;
        private Vector3 _glowBaseScale = Vector3.one;
        private float _idlePhase;

        private static readonly Color IdleEmberColor = new Color(1f, 0.56f, 0.28f, 0.90f);
        private static readonly Color HotEmberColor = new Color(1f, 0.85f, 0.46f, 1f);
        private static readonly Color OverheatBurstColor = new Color(1f, 0.42f, 0.17f, 1f);

        private void Awake()
        {
            if (emberGlowRenderer != null)
            {
                _glowOrigin = emberGlowRenderer.transform.localPosition;
                _glowBaseScale = emberGlowRenderer.transform.localScale;
            }
            _idlePhase = transform.position.x * 0.9f;
        }

        private void Update()
        {
            if (emberGlowRenderer == null) return;
            float idlePulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 4.5f + _idlePhase);
            if (_holdRatio <= 0.001f)
            {
                Color c = IdleEmberColor;
                c.a = idlePulse;
                emberGlowRenderer.color = c;
            }
        }

        private float _holdRatio;

        public void SetHoldProgress(float ratio)
        {
            _holdRatio = Mathf.Clamp01(ratio);
            if (emberGlowRenderer == null) return;

            if (_holdRatio <= 0.001f)
            {
                emberGlowRenderer.transform.localPosition = _glowOrigin;
                emberGlowRenderer.transform.localScale = _glowBaseScale;
                emberGlowRenderer.color = IdleEmberColor;
                return;
            }

            float jitter = _holdRatio * 0.08f;
            emberGlowRenderer.transform.localPosition = _glowOrigin + new Vector3(
                Mathf.Sin(Time.time * 52f) * jitter,
                Mathf.Cos(Time.time * 47f) * jitter,
                0f);
            float scaleMul = 1f + _holdRatio * 0.28f;
            emberGlowRenderer.transform.localScale = _glowBaseScale * scaleMul;
            emberGlowRenderer.color = Color.Lerp(IdleEmberColor, HotEmberColor, _holdRatio);
        }

        public void TriggerOverheatBurst()
        {
            SetHoldProgress(0f);
            GameJuice.Burst(transform.position, OverheatBurstColor, 14, 6.2f, 0.18f);
        }
    }
}
