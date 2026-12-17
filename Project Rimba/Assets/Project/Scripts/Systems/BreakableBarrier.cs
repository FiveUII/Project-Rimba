using System.Collections;
using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Destructible wooden barrier (door or fragile 2F window) that breaks from melee strikes or Dash.
    /// Root holds an Enemy-layer trigger for hits/Dash; an optional child SolidBlocker sits on Ground.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BreakableBarrier : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHp = 50f;
        [SerializeField] private bool breakOnDash = false;
        [SerializeField] private float shakeIntensity = 0.22f;
        [SerializeField] private float shakeDuration = 0.14f;

        private SpriteRenderer _sprite;
        private Color _baseColor = Color.white;
        private float _hp;
        private bool _broken;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            _hp = maxHp;
            _sprite = GetComponentInChildren<SpriteRenderer>();
            if (_sprite != null) _baseColor = _sprite.color;
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_broken) return;
            _hp -= amount;
            if (_hp <= 0f)
            {
                Shatter();
                return;
            }

            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private void OnTriggerEnter2D(Collider2D other) => TryDashBreak(other);

        private void OnTriggerStay2D(Collider2D other) => TryDashBreak(other);

        private void TryDashBreak(Collider2D other)
        {
            if (!breakOnDash || _broken) return;
            if (other.TryGetComponent(out OrangutanController player) && player.IsDashing)
            {
                Shatter();
            }
        }

        private IEnumerator FlashRoutine()
        {
            if (_sprite != null) _sprite.color = new Color(1f, 0.72f, 0.45f, 1f);
            yield return new WaitForSeconds(0.09f);
            if (_sprite != null && !_broken) _sprite.color = _baseColor;
            _flashRoutine = null;
        }

        private void Shatter()
        {
            if (_broken) return;
            _broken = true;

            var cols = GetComponentsInChildren<Collider2D>();
            foreach (var c in cols) c.enabled = false;

            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(shakeIntensity, shakeDuration);
            }

            GameJuice.Play(SfxId.EnvWoodBreak, 0.82f, 0.02f);
            GameJuice.Burst(transform.position, new Color(0.65f, 0.42f, 0.22f, 1f), 14, 6f, 0.17f);
            Debug.Log($"[BreakableBarrier] {gameObject.name} hancur!");
            Destroy(gameObject);
        }
    }
}
