using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    [RequireComponent(typeof(Collider2D))]
    public class AxeProjectile : MonoBehaviour, IDamageable
    {
        [SerializeField] private float speed = 8.5f;
        [SerializeField] private float spinSpeed = 720f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float lifetime = 3.5f;

        private Vector2 _dir = Vector2.left;
        private float _timer;
        private int _groundLayer;
        private int _enemyLayer;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[4];
        private bool _parried;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = _groundLayer >= 0,
                layerMask = _groundLayer >= 0 ? (1 << _groundLayer) : 0,
                useTriggers = false
            };
        }

        public void Initialize(Vector2 direction)
        {
            _dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
            _timer = lifetime;
        }

        private void Update()
        {
            float step = speed * Time.deltaTime;
            if (_groundLayer >= 0)
            {
                int hitCount = Physics2D.Raycast(transform.position, _dir, _groundFilter, _hits, step + 0.28f);
                for (int i = 0; i < hitCount; i++)
                {
                    if (IsSolidGround(_hits[i].collider))
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            transform.Translate(_dir * step, Space.World);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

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
            speed *= 1.95f;
            _timer = 2.5f;

            Vector2 bestDir = -_dir;
            float bestDist = 16f;
            void CheckCandidate(Component comp, bool defeated)
            {
                if (comp == null || defeated) return;
                Vector2 toEnemy = (Vector2)comp.transform.position + Vector2.up * 1.3f - (Vector2)transform.position;
                float d = toEnemy.magnitude;
                if (d < bestDist && d > 0.1f)
                {
                    bestDist = d;
                    bestDir = toEnemy / d;
                }
            }
            foreach (var logger in Object.FindObjectsByType<AxeLumberjack>()) CheckCandidate(logger, logger.IsDefeated);
            foreach (var torch in Object.FindObjectsByType<TorchLogger>()) CheckCandidate(torch, torch.IsDefeated);
            foreach (var chain in Object.FindObjectsByType<ChainsawLogger>()) CheckCandidate(chain, chain.IsDefeated);
            foreach (var boss in Object.FindObjectsByType<ArsonistBoss>()) CheckCandidate(boss, boss.IsDefeated);
            _dir = bestDir.normalized;

            if (_sr != null) _sr.color = new Color(1f, 0.92f, 0.4f, 1f);

            var adr = Object.FindAnyObjectByType<PlayerAdrenaline>();
            if (adr != null) adr.AddAdrenaline(30f);

            var ctrl = Object.FindAnyObjectByType<OrangutanController>();
            if (ctrl != null) ctrl.NotifyParrySuccess(0.055f);
            else if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.22f, 0.12f);
            }
            GameJuice.Play(SfxId.EnParryMetal, 0.88f, 0.02f);
            GameJuice.Burst(transform.position, new Color(1f, 0.9f, 0.35f, 1f), 14, 6.5f, 0.16f);
            StyleTracker.RecordStyle("AXE PARRY!", 250, "parry", transform.position + Vector3.up * 0.8f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_parried)
            {
                if (other.gameObject.layer == _enemyLayer && other.TryGetComponent(out IDamageable enemy))
                {
                    if ((other.TryGetComponent(out AxeLumberjack a) && a.IsDefeated)
                        || (other.TryGetComponent(out TorchLogger t) && t.IsDefeated)
                        || (other.TryGetComponent(out ChainsawLogger c) && c.IsDefeated)
                        || (other.TryGetComponent(out ArsonistBoss b) && b.IsDefeated))
                    {
                        return;
                    }
                    enemy.TakeDamage(100f, _dir);
                    GameJuice.Burst(transform.position, new Color(1f, 0.85f, 0.3f, 1f), 14, 6.5f, 0.17f);
                    Destroy(gameObject);
                    return;
                }
                if (IsSolidGround(other)) Destroy(gameObject);
                return;
            }

            if (other.TryGetComponent<OrangutanController>(out _) && other.TryGetComponent(out IDamageable target))
            {
                target.TakeDamage(damage, _dir);
                Destroy(gameObject);
                return;
            }

            if (IsSolidGround(other))
            {
                Destroy(gameObject);
            }
        }

        private bool IsSolidGround(Collider2D col)
        {
            return col != null
                && col.gameObject.layer == _groundLayer
                && !col.usedByEffector
                && col.GetComponent<PlatformEffector2D>() == null;
        }
    }
}
