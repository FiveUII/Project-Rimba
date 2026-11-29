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

        public event Action<int, int> OnHealthChanged;
        public event Action OnDamaged;
        public event Action OnHealed;
        public event Action OnDied;

        public int CurrentSegments { get; private set; }
        public int MaxSegments => maxSegments;

        private float _invincibleUntil;
        private SpriteRenderer _sprite;
        private Coroutine _blinkRoutine;

        private void Awake()
        {
            CurrentSegments = maxSegments;
            _sprite = GetComponentInChildren<SpriteRenderer>();
        }

        public void ReviveFull()
        {
            CurrentSegments = maxSegments;
            _invincibleUntil = Time.time + 1.0f;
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
            if (CurrentSegments <= 0 || Time.time < _invincibleUntil) return;

            CurrentSegments = Mathf.Max(0, CurrentSegments - 1);
            _invincibleUntil = Time.time + invincibilityDuration;

            Debug.Log($"[PlayerHealth] Kena serangan! Sisa Daun: {CurrentSegments}/{maxSegments}");
            OnHealthChanged?.Invoke(CurrentSegments, maxSegments);
            OnDamaged?.Invoke();

            GameJuice.Play(SfxId.Hurt, 0.75f);
            GameJuice.Burst(transform.position, new Color(1f, 0.3f, 0.25f, 1f), 12, 6f, 0.16f);
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.26f, 0.16f);
            }

            if (CurrentSegments == 0)
            {
                Debug.Log("[PlayerHealth] Orang Utan tumbang!");
                OnDied?.Invoke();
                return;
            }

            if (TryGetComponent(out Rigidbody2D rb))
            {
                float kbX = Mathf.Abs(hitNormal.x) > 0.05f ? Mathf.Sign(hitNormal.x) * 6.5f : 0f;
                rb.linearVelocity = new Vector2(kbX, Mathf.Max(rb.linearVelocity.y, 7.5f));
            }
            if (_sprite != null)
            {
                if (_blinkRoutine != null) StopCoroutine(_blinkRoutine);
                _blinkRoutine = StartCoroutine(BlinkRoutine());
            }
        }

        private IEnumerator BlinkRoutine()
        {
            float end = Time.time + 0.9f;
            bool red = true;
            while (Time.time < end)
            {
                if (_sprite != null) _sprite.color = red ? new Color(1f, 0.45f, 0.45f, 0.7f) : Color.white;
                red = !red;
                yield return new WaitForSeconds(0.08f);
            }
            if (_sprite != null) _sprite.color = Color.white;
            _blinkRoutine = null;
        }

        public void Heal(int segments = 1)
        {
            if (CurrentSegments <= 0 || CurrentSegments >= maxSegments) return;

            CurrentSegments = Mathf.Min(maxSegments, CurrentSegments + segments);
            Debug.Log($"[PlayerHealth] Heal! Sisa Daun: {CurrentSegments}/{maxSegments}");
            GameJuice.Play(SfxId.Chime, 0.65f, 0.04f);
            GameJuice.Burst(transform.position, new Color(0.45f, 1f, 0.45f, 1f), 10, 4.5f, 0.15f);
            OnHealthChanged?.Invoke(CurrentSegments, maxSegments);
            OnHealed?.Invoke();
        }
    }
}
