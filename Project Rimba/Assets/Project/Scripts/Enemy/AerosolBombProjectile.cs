using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    /// <summary>
    /// Pressurized aerosol can thrown by ArsonistBoss.
    /// Explodes into a burning ground pool after landing unless parried back via melee (IDamageable).
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
    public class AerosolBombProjectile : MonoBehaviour, IDamageable
    {
        [SerializeField] private float damage = 1f;
        [SerializeField] private float explodeDelayAfterLand = 1.0f;
        [SerializeField] private float poolDuration = 4.0f;
        [SerializeField] private float poolWidth = 3.2f;
        [SerializeField] private float spinSpeed = 480f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private ArsonistBoss _boss;
        private Sprite _firePoolSprite;
        private Sprite[] _firePoolFrames;
        private int _groundLayer;
        private float _spawnTime;
        private float _fuseTimer;
        private float _emberTimer;
        private bool _landed;
        private bool _deflected;
        private bool _isShinyParryCan;

        private static readonly Color FuseColor = new Color(1f, 0.48f, 0.20f, 1f);
        private static readonly Color ShinyRedColor = new Color(1f, 0.24f, 0.20f, 1f);
        private static readonly Color ParryColor = new Color(1f, 0.847f, 0.459f, 1f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _groundLayer = LayerMask.NameToLayer("Ground");
        }

        public void Initialize(Vector2 initialVelocity, ArsonistBoss owner, Sprite firePoolSprite, bool isShinyParryCan = false, Sprite[] firePoolFrames = null)
        {
            _boss = owner;
            _firePoolSprite = firePoolSprite;
            _firePoolFrames = firePoolFrames;
            if (_firePoolSprite == null && _firePoolFrames != null && _firePoolFrames.Length > 0)
            {
                _firePoolSprite = _firePoolFrames[0];
            }
            _spawnTime = Time.time;
            _landed = false;
            _deflected = false;
            _isShinyParryCan = isShinyParryCan;
            transform.localScale = isShinyParryCan ? Vector3.one * 1.25f : Vector3.one;
            if (_rb != null)
            {
                _rb.gravityScale = 1.5f;
                _rb.linearVelocity = initialVelocity;
            }
            if (_sr != null) _sr.color = isShinyParryCan ? ShinyRedColor : Color.white;
        }

        private void Update()
        {
            if (!_landed)
            {
                transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
                if (_isShinyParryCan && !_deflected && _sr != null)
                {
                    float glint = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                    _sr.color = Color.Lerp(ShinyRedColor, ParryColor, glint);
                }
            }
            else
            {
                _fuseTimer -= Time.deltaTime;
                if (_sr != null)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * (_isShinyParryCan ? 36f : 28f));
                    _sr.color = _isShinyParryCan
                        ? Color.Lerp(ShinyRedColor, ParryColor, flash)
                        : Color.Lerp(FuseColor, Color.white, flash);
                }
                if (_fuseTimer <= 0f)
                {
                    DetonateToFirePool();
                    return;
                }
            }

            _emberTimer -= Time.deltaTime;
            if (_emberTimer <= 0f)
            {
                _emberTimer = 0.09f;
                GameJuice.Burst(transform.position, _deflected ? ParryColor : FuseColor, 2, 2.0f, 0.12f);
            }

            if (Time.time - _spawnTime > 6.5f)
            {
                Destroy(gameObject);
            }
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_deflected) return;
            _deflected = true;
            _landed = false;

            Vector2 dir = _boss != null && !_boss.IsDefeated
                ? ((Vector2)_boss.transform.position + Vector2.up * 2.4f - (Vector2)transform.position).normalized
                : Vector2.right;

            if (_rb != null)
            {
                _rb.gravityScale = 0.45f;
                _rb.linearVelocity = dir * 18f + Vector2.up * 1.6f;
            }
            if (_sr != null) _sr.color = ParryColor;

            var adr = Object.FindAnyObjectByType<PlayerAdrenaline>();
            if (adr != null) adr.AddAdrenaline(30f);
            var ctrl = Object.FindAnyObjectByType<OrangutanController>();
            if (ctrl != null) ctrl.NotifyParrySuccess(0.055f);
            else if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.22f, 0.14f);
            }
            GameJuice.Play(SfxId.EnParryMetal, 0.90f, 0.02f);
            GameJuice.Burst(transform.position, ParryColor, 14, 6.5f, 0.16f);
            StyleTracker.RecordStyle("CAN PARRY!", 200, "parry", transform.position + Vector3.up * 0.8f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_deflected)
            {
                if (other.TryGetComponent(out ArsonistBoss boss) && !boss.IsDefeated)
                {
                    boss.OnParriedCanHit(_isShinyParryCan ? 105f : 75f, forceFullStagger: true);
                    GameJuice.Burst(transform.position, ParryColor, 18, 7.2f, 0.18f);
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
                DetonateToFirePool();
                return;
            }

            if (!_landed && Time.time - _spawnTime >= 0.08f && IsSolidGround(other))
            {
                _landed = true;
                _fuseTimer = explodeDelayAfterLand;
                if (_rb != null)
                {
                    _rb.gravityScale = 0f;
                    _rb.linearVelocity = Vector2.zero;
                }
                GameJuice.Burst(transform.position, FuseColor, 5, 3.0f, 0.12f);
            }
        }

        private void DetonateToFirePool()
        {
            GameJuice.Play(SfxId.BossCanExplode, 0.84f, 0.02f);
            GameJuice.Burst(transform.position, FuseColor, 16, 6.0f, 0.18f);
            SpawnFirePool(transform.position);
            Destroy(gameObject);
        }

        private void SpawnFirePool(Vector3 centerPos)
        {
            bool hasFrames = _firePoolFrames != null && _firePoolFrames.Length > 0;
            Sprite baseSp = hasFrames ? _firePoolFrames[0] : _firePoolSprite;
            if (baseSp == null) return;

            float floorY = centerPos.y;
            if (_groundLayer >= 0)
            {
                RaycastHit2D hit = Physics2D.Raycast((Vector2)centerPos + Vector2.up * 0.4f, Vector2.down, 24.0f, 1 << _groundLayer);
                if (hit.collider == null) return;
                floorY = hit.point.y;
            }

            var poolGo = new GameObject("Aerosol_FirePool");
            poolGo.transform.position = new Vector3(centerPos.x, floorY, 0f);

            float yOff = hasFrames ? 0f : 0.42f;
            for (int i = -1; i <= 1; i++)
            {
                var flame = new GameObject($"PoolFlame_{i}") { layer = 0 };
                flame.transform.SetParent(poolGo.transform, false);
                flame.transform.localPosition = new Vector3(i * 0.95f, yOff, 0f);
                var sr = flame.AddComponent<SpriteRenderer>();
                sr.sprite = hasFrames ? _firePoolFrames[(i + 1) % _firePoolFrames.Length] : baseSp;
                sr.sortingOrder = 4;
                sr.flipX = i == 0;
            }

            var box = poolGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.offset = new Vector2(0f, 0.4f);
            box.size = new Vector2(poolWidth, 0.75f);

            var pool = poolGo.AddComponent<TimedFirePool>();
            pool.Initialize(poolDuration, _firePoolFrames);
        }

        private bool IsSolidGround(Collider2D col)
        {
            if (col == null || col.gameObject.layer != _groundLayer) return false;
            return !col.isTrigger && !col.usedByEffector && col.GetComponent<PlatformEffector2D>() == null;
        }
    }

    public class TimedFirePool : MonoBehaviour
    {
        private float _remaining = 4.0f;
        private float _nextHitTime;
        private bool _permanent;
        private Sprite[] _animFrames;
        private SpriteRenderer[] _renderers;

        public bool IsPermanent => _permanent;

        public void Initialize(float duration, Sprite[] animFrames = null)
        {
            _permanent = duration < 0f;
            _remaining = duration;
            _animFrames = animFrames;
            if (_animFrames != null && _animFrames.Length > 0)
            {
                _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            }
        }

        private void Update()
        {
            if (_animFrames != null && _animFrames.Length > 0 && _renderers != null)
            {
                int baseFrame = Mathf.FloorToInt(Time.time * 10f) % _animFrames.Length;
                if (baseFrame < 0) baseFrame += _animFrames.Length;
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].sprite = _animFrames[(baseFrame + i) % _animFrames.Length];
                    }
                }
            }

            if (_permanent) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (Time.time < _nextHitTime) return;
            if (!other.TryGetComponent(out PlayerHealth ph) || ph.CurrentSegments <= 0) return;
            _nextHitTime = Time.time + 0.8f;
            ph.TakeDamage(1f, Vector2.up);
            ph.ApplyBurn();
        }
    }
}
