using System;
using System.Collections;
using UnityEngine;
using ProjectRimba.Systems;

namespace ProjectRimba.Player
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxSegments = 5;
        [SerializeField] private float invincibilityDuration = 1.2f;
        [SerializeField] private float burnTickInterval = 4.0f;

        public event Action<int, int> OnHealthChanged;
        public event Action OnDamaged;
        public event Action OnHealed;
        public event Action OnDied;
        public event Action<bool> OnBurnChanged;

        public int CurrentSegments { get; private set; }
        public int MaxSegments => maxSegments;
        public bool IsBurning { get; private set; }

        private float _invincibleUntil;
        private float _lastDamageTime = -10f;
        private float _burnTickTimer;
        private float _burnVfxTimer;
        private SpriteRenderer _sprite;
        private Coroutine _blinkRoutine;

        private static readonly Color BurnEmberColor = new Color(1f, 0.42f, 0.17f, 1f);
        private static readonly Color BurnTintColor = new Color(1f, 0.68f, 0.42f, 1f);
        private static readonly Color ExtinguishColor = new Color(0.48f, 0.77f, 0.41f, 1f);

        private void Awake()
        {
            maxSegments = GameDifficulty.PlayerMaxHp;
            invincibilityDuration = GameDifficulty.PlayerInvincibilityDuration;
            burnTickInterval = GameDifficulty.BurnTickInterval;
            CurrentSegments = maxSegments;
            _sprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            if (!IsBurning || CurrentSegments <= 0) return;

            _burnVfxTimer -= Time.deltaTime;
            if (_burnVfxTimer <= 0f)
            {
                _burnVfxTimer = 0.28f;
                GameJuice.Burst(transform.position + Vector3.up * 0.55f, BurnEmberColor, 4, 2.8f, 0.14f);
            }

            if (_blinkRoutine == null && _sprite != null)
            {
                _sprite.color = BurnTintColor;
            }

            _burnTickTimer -= Time.deltaTime;
            if (_burnTickTimer <= 0f)
            {
                _burnTickTimer = burnTickInterval;
                TakeDamageInternal(1f, Vector2.zero, true);
            }
        }

        public void ApplyBurn()
        {
            if (CurrentSegments <= 0) return;
            if (Time.time < _invincibleUntil && Time.time - _lastDamageTime > 0.05f) return;
            GameJuice.Burst(transform.position + Vector3.up * 0.55f, BurnEmberColor, 10, 4.5f, 0.16f);
            if (IsBurning) return;

            IsBurning = true;
            _burnTickTimer = burnTickInterval;
            _burnVfxTimer = 0.15f;
            OnBurnChanged?.Invoke(true);
        }

        public void ExtinguishBurn()
        {
            if (!IsBurning) return;

            IsBurning = false;
            _burnTickTimer = 0f;
            if (_blinkRoutine == null && _sprite != null) _sprite.color = Color.white;
            GameJuice.Burst(transform.position + Vector3.up * 0.55f, ExtinguishColor, 10, 4.2f, 0.15f);
            OnBurnChanged?.Invoke(false);
        }

        public void ReviveFull()
        {
            ExtinguishBurn();
            CurrentSegments = maxSegments;
            _invincibleUntil = Time.time + 2.2f;
            if (_blinkRoutine != null)
            {
                StopCoroutine(_blinkRoutine);
                _blinkRoutine = null;
            }
            if (_sprite != null) _sprite.color = Color.white;
            OnHealthChanged?.Invoke(CurrentSegments, maxSegments);
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            TakeDamageInternal(amount, hitNormal, false);
        }

        private void TakeDamageInternal(float amount, Vector2 hitNormal, bool isBurnTick)
        {
            if (CurrentSegments <= 0 || Time.time < _invincibleUntil) return;

            _lastDamageTime = Time.time;
            int damageSegments = Mathf.Max(1, Mathf.RoundToInt(amount));
            CurrentSegments = Mathf.Max(0, CurrentSegments - damageSegments);
            _invincibleUntil = Time.time + invincibilityDuration;

            Debug.Log($"[PlayerHealth] Kena serangan! Sisa Daun: {CurrentSegments}/{maxSegments}");
            OnHealthChanged?.Invoke(CurrentSegments, maxSegments);
            OnDamaged?.Invoke();

            GameJuice.Play(CurrentSegments == 0 ? SfxId.OuDeath : SfxId.OuHurt, CurrentSegments == 0 ? 0.92f : 0.85f, 0.02f);
            GameJuice.Burst(transform.position, new Color(1f, 0.3f, 0.25f, 1f), 12, 6f, 0.16f);
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.26f, 0.16f);
            }

            if (CurrentSegments == 0)
            {
                Debug.Log("[PlayerHealth] Orang Utan tumbang!");
                ExtinguishBurn();
                OnDied?.Invoke();
                return;
            }

            if (!isBurnTick)
            {
                if (TryGetComponent(out OrangutanController ctrl)) ctrl.TriggerExternalHitStop(0.06f);

                if (TryGetComponent(out Rigidbody2D rb))
                {
                    float kbX = Mathf.Abs(hitNormal.x) > 0.05f ? Mathf.Sign(hitNormal.x) * 6.5f : rb.linearVelocity.x;
                    rb.linearVelocity = new Vector2(kbX, Mathf.Max(rb.linearVelocity.y, 7.5f));
                }
            }
            if (_sprite != null)
            {
                if (_blinkRoutine != null) StopCoroutine(_blinkRoutine);
                _blinkRoutine = StartCoroutine(BlinkRoutine());
            }
        }

        public void InstantKill()
        {
            if (CurrentSegments <= 0) return;

            CurrentSegments = 0;
            Debug.Log("[PlayerHealth] Orang Utan tumbang (tertelan inti tembok api)!");
            OnHealthChanged?.Invoke(CurrentSegments, maxSegments);
            OnDamaged?.Invoke();

            GameJuice.Play(SfxId.OuDeath, 0.92f, 0.02f);
            GameJuice.Burst(transform.position, new Color(1f, 0.3f, 0.25f, 1f), 16, 7f, 0.18f);
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.32f, 0.22f);
            }

            ExtinguishBurn();
            OnDied?.Invoke();
        }

        private IEnumerator BlinkRoutine()
        {
            float end = Time.time + 0.9f;
            bool red = true;
            while (Time.time < end)
            {
                if (_sprite != null) _sprite.color = red ? new Color(1f, 0.45f, 0.45f, 0.7f) : (IsBurning ? BurnTintColor : Color.white);
                red = !red;
                yield return new WaitForSeconds(0.08f);
            }
            if (_sprite != null) _sprite.color = IsBurning ? BurnTintColor : Color.white;
            _blinkRoutine = null;
        }

        public void GrantBriefInvincibility(float duration)
        {
            if (duration <= 0f) return;
            _invincibleUntil = Mathf.Max(_invincibleUntil, Time.time + duration);
        }

        public void Heal(int segments = 1)
        {
            if (CurrentSegments <= 0) return;

            ExtinguishBurn();
            if (CurrentSegments >= maxSegments) return;

            CurrentSegments = Mathf.Min(maxSegments, CurrentSegments + segments);
            Debug.Log($"[PlayerHealth] Heal! Sisa Daun: {CurrentSegments}/{maxSegments}");
            OnHealthChanged?.Invoke(CurrentSegments, maxSegments);
            OnHealed?.Invoke();
        }
    }
}
