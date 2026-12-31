using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    /// <summary>
    /// Parabolic fire projectile thrown by TorchLogger that inflicts Burn and can be melee-parried.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
    public class FireProjectile : MonoBehaviour, IDamageable
    {
        [SerializeField] private float spinSpeed = 540f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float lifetime = 4.0f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private int _groundLayer;
        private int _enemyLayer;
        private float _timer;
        private float _emberTimer;
        private float _spawnTime;
        private bool _parried;

        private static readonly Color FireColor = new Color(1f, 0.42f, 0.17f, 1f);
        private static readonly Color ParryColor = new Color(1f, 0.90f, 0.35f, 1f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
        }

        public void Initialize(Vector2 initialVelocity)
        {
            _spawnTime = Time.time;
            _timer = lifetime;
            _parried = false;
            if (_rb != null)
            {
                _rb.gravityScale = 1.6f;
                _rb.linearVelocity = initialVelocity;
            }
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            _emberTimer -= Time.deltaTime;
            if (_emberTimer <= 0f)
            {
                _emberTimer = 0.08f;
                GameJuice.Burst(transform.position, _parried ? ParryColor : FireColor, 2, 1.8f, 0.12f);
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Destroy(gameObject);
            }
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_parried) return;
            _parried = true;
            _timer = 2.6f;

            Vector2 dir = FindParryDirection();
            if (_rb != null)
            {
                _rb.gravityScale = 0.55f;
                _rb.linearVelocity = dir * 15f + Vector2.up * 2.2f;
            }
            if (_sr != null) _sr.color = ParryColor;

            var adr = Object.FindAnyObjectByType<PlayerAdrenaline>();
            if (adr != null) adr.AddAdrenaline(30f);
            var ctrl = Object.FindAnyObjectByType<OrangutanController>();
            if (ctrl != null) ctrl.NotifyParrySuccess(0.055f);
            else if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.22f, 0.12f);
            }
            GameJuice.Play(SfxId.EnParryFire, 0.88f, 0.02f);
            GameJuice.Burst(transform.position, ParryColor, 12, 6.2f, 0.16f);
            StyleTracker.RecordStyle("FIRE PARRY!", 150, "parry", transform.position + Vector3.up * 0.8f);
        }

        private Vector2 FindParryDirection()
        {
            Vector2 bestDir = _rb != null && _rb.linearVelocity.sqrMagnitude > 0.1f ? -_rb.linearVelocity.normalized : Vector2.right;
            float bestDist = 18f;

            void CheckCandidate(Component comp, bool defeated)
            {
                if (comp == null || defeated) return;
                Vector2 toEnemy = (Vector2)comp.transform.position + Vector2.up * 1.4f - (Vector2)transform.position;
                float d = toEnemy.magnitude;
                if (d < bestDist && d > 0.1f)
                {
                    bestDist = d;
                    bestDir = toEnemy / d;
                }
            }

            foreach (var t in Object.FindObjectsByType<TorchLogger>()) CheckCandidate(t, t.IsDefeated);
            foreach (var c in Object.FindObjectsByType<ChainsawLogger>()) CheckCandidate(c, c.IsDefeated);
            foreach (var a in Object.FindObjectsByType<AxeLumberjack>()) CheckCandidate(a, a.IsDefeated);
            return bestDir.normalized;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_parried)
            {
                if (other.gameObject.layer == _enemyLayer && other.TryGetComponent(out IDamageable enemy))
                {
                    enemy.TakeDamage(80f, _rb != null ? _rb.linearVelocity.normalized : Vector2.right);
                    GameJuice.Burst(transform.position, ParryColor, 14, 6.5f, 0.17f);
                    Destroy(gameObject);
                    return;
                }
                if (IsSolidGround(other))
                {
                    GameJuice.Burst(transform.position, ParryColor, 8, 4.2f, 0.14f);
                    Destroy(gameObject);
                }
                return;
            }

            if (other.TryGetComponent<OrangutanController>(out _))
            {
                if (other.TryGetComponent(out IDamageable target))
                {
                    target.TakeDamage(damage, _rb != null ? _rb.linearVelocity.normalized : Vector2.left);
                }
                if (other.TryGetComponent(out PlayerHealth ph))
                {
                    ph.ApplyBurn();
                }
                GameJuice.Burst(transform.position, FireColor, 12, 5.5f, 0.16f);
                Destroy(gameObject);
                return;
            }

            if (Time.time - _spawnTime >= 0.08f && IsSolidGround(other))
            {
                GameJuice.Burst(transform.position, FireColor, 8, 4.0f, 0.14f);
                Destroy(gameObject);
            }
        }

        private bool IsSolidGround(Collider2D col)
        {
            if (col == null || col.gameObject.layer != _groundLayer) return false;
            return !col.isTrigger && !col.usedByEffector && col.GetComponent<PlatformEffector2D>() == null;
        }
    }
}
