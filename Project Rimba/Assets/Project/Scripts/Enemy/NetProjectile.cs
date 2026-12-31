using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    /// <summary>
    /// Capture net projectile thrown by NetTrapper. Dodge with Dash, parry with melee,
    /// or mash [SPACE]/[KLIK KIRI] to rip free when snared.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
    public class NetProjectile : MonoBehaviour, IDamageable
    {
        [SerializeField] private float snareDuration = 1.65f;
        [SerializeField] private float reflectedDamage = 65f;
        [SerializeField] private float maxLifetime = 2.8f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private bool _reflected;
        private float _lifeTimer;
        private int _groundLayer;

        private static readonly Color RopeColor = new Color(0.85f, 0.72f, 0.48f, 1f);
        private static readonly Color ParryColor = new Color(1f, 0.88f, 0.35f, 1f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponentInChildren<SpriteRenderer>();
            _groundLayer = LayerMask.NameToLayer("Ground");
        }

        public void Initialize(Vector2 initialVelocity)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            _rb.linearVelocity = initialVelocity;
            _lifeTimer = maxLifetime;
        }

        private void Update()
        {
            _lifeTimer -= Time.deltaTime;
            if (_lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.Rotate(0f, 0f, (_reflected ? -640f : 420f) * Time.deltaTime);
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_reflected) return;
            _reflected = true;
            _lifeTimer = 2.4f;

            Vector2 dir = FindNearestEnemyDir(hitNormal);
            _rb.gravityScale = 0.25f;
            _rb.linearVelocity = dir * 18.5f;
            if (_sr != null) _sr.color = ParryColor;

            GameJuice.Play(SfxId.EnParryMetal, 0.85f, 0.03f);
            GameJuice.Burst(transform.position, ParryColor, 10, 5.5f, 0.15f);
            StyleTracker.RecordStyle("NET PARRY!", 200, "parry", transform.position + Vector3.up * 0.8f);
        }

        private Vector2 FindNearestEnemyDir(Vector2 fallback)
        {
            Transform best = null;
            float bestDist = float.MaxValue;

            void Check(MonoBehaviour mb, bool defeated)
            {
                if (mb == null || defeated) return;
                float d = Vector2.Distance(transform.position, mb.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = mb.transform;
                }
            }

            foreach (var n in Object.FindObjectsByType<NetTrapper>()) Check(n, n.IsDefeated);
            foreach (var a in Object.FindObjectsByType<AxeLumberjack>()) Check(a, a.IsDefeated);
            foreach (var t in Object.FindObjectsByType<TorchLogger>()) Check(t, t.IsDefeated);
            foreach (var c in Object.FindObjectsByType<ChainsawLogger>()) Check(c, c.IsDefeated);

            if (best != null)
            {
                Vector2 delta = ((Vector2)best.position + Vector2.up * 1.1f) - (Vector2)transform.position;
                if (delta.sqrMagnitude > 0.01f) return delta.normalized;
            }
            return fallback.sqrMagnitude > 0.01f ? fallback.normalized : Vector2.right;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            if (_groundLayer >= 0 && other.gameObject.layer == _groundLayer)
            {
                if (!other.usedByEffector && other.GetComponent<PlatformEffector2D>() == null)
                {
                    GameJuice.Burst(transform.position, RopeColor, 6, 3.0f, 0.14f);
                    Destroy(gameObject);
                }
                return;
            }

            if (_reflected)
            {
                if (other.TryGetComponent(out OrangutanController _)) return;
                if (other.TryGetComponent(out NetTrapper nt) && nt.IsDefeated) return;
                if (other.TryGetComponent(out AxeLumberjack ax) && ax.IsDefeated) return;
                if (other.TryGetComponent(out TorchLogger tl) && tl.IsDefeated) return;
                if (other.TryGetComponent(out ChainsawLogger cl) && cl.IsDefeated) return;

                if (other.TryGetComponent(out IDamageable dmg))
                {
                    Vector2 pushDir = _rb.linearVelocity.sqrMagnitude > 0.01f ? _rb.linearVelocity.normalized : Vector2.right;
                    dmg.TakeDamage(reflectedDamage, pushDir);
                    if (other.TryGetComponent(out IKnockbackable kb))
                    {
                        kb.ApplyHeavyKnockback(new Vector2(Mathf.Sign(pushDir.x) * 9.5f, 0f), 0.30f, interruptHeavy: false);
                    }
                    GameJuice.Burst(transform.position, ParryColor, 10, 5.0f, 0.15f);
                    Destroy(gameObject);
                }
                return;
            }

            if (other.TryGetComponent(out OrangutanController player))
            {
                if (player.IsDashing) return;
                player.ApplyNetSnare(snareDuration);
                Destroy(gameObject);
            }
        }
    }
}
