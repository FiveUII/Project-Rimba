using System.Collections;
using UnityEngine;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    [RequireComponent(typeof(Collider2D))]
    public class AxeLumberjack : MonoBehaviour, IDamageable
    {
        private enum State { Patrol, Windup, Cooldown, Defeated }

        [Header("Stats")]
        [SerializeField] private float maxHp = 60f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float patrolRange = 3f;
        [SerializeField] private float patrolPauseDuration = 0.45f;

        [Header("Combat")]
        [SerializeField] private Transform playerTorso;
        [SerializeField] private float attackRange = 2f;
        [SerializeField] private float throwRange = 7.5f;
        [SerializeField] private float windupDuration = 0.6f;
        [SerializeField] private float attackCooldown = 1.2f;
        [SerializeField] private GameObject axeProjectilePrefab;
        [SerializeField] private Vector2 throwSpawnOffset = new Vector2(0f, 0.25f);
        [SerializeField] private float aimLockBeforeThrow = 0.22f;
        [SerializeField] private Color trajectoryColor = new Color(1f, 0.35f, 0.22f, 0.78f);

        public event System.Action OnAttack;
        public event System.Action OnThrow;
        public event System.Action OnHurt;
        public event System.Action OnDefeated;
        public event System.Action<bool> OnWindupStarted;
        public bool IsMoving => _state == State.Patrol && patrolRange > 0.05f && _patrolPauseTimer <= 0f;
        public bool IsWindingUp => _state == State.Windup;
        public bool IsDefeated => _state == State.Defeated;
        public bool IsThrowWindup => _isThrowWindup;
        public int PatrolDir => _patrolDir;

        private SpriteRenderer _sprite;
        private bool _hasAnimator;
        private Color _baseColor;
        private State _state = State.Patrol;
        private Vector2 _startPos;
        private float _currentHp;
        private float _stateTimer;
        private int _patrolDir = 1;
        private float _patrolPauseTimer;
        private LineRenderer _trajectoryLine;
        private Vector2 _lockedThrowDir = Vector2.right;
        private bool _isThrowWindup;
        private float _koSlideVelX;
        private Coroutine _hitFlashRoutine;
        private int _groundLayer;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _losHits = new RaycastHit2D[4];

        private void Awake()
        {
            _currentHp = maxHp;
            _startPos = transform.position;
            _sprite = GetComponentInChildren<SpriteRenderer>();
            var anim = GetComponentInChildren<Animator>();
            _hasAnimator = anim != null && anim.runtimeAnimatorController != null;
            if (_sprite != null)
            {
                _baseColor = _sprite.color;
            }

            _groundLayer = LayerMask.NameToLayer("Ground");
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = _groundLayer >= 0,
                layerMask = _groundLayer >= 0 ? (1 << _groundLayer) : 0,
                useTriggers = false
            };

            var lineObj = new GameObject("ThrowTrajectory_Line");
            lineObj.transform.SetParent(transform, false);
            _trajectoryLine = lineObj.AddComponent<LineRenderer>();
            _trajectoryLine.useWorldSpace = true;
            _trajectoryLine.positionCount = 2;
            _trajectoryLine.startWidth = 0.08f;
            _trajectoryLine.endWidth = 0.03f;
            _trajectoryLine.sortingOrder = 11;
            _trajectoryLine.material = new Material(Shader.Find("Sprites/Default"));
            _trajectoryLine.startColor = trajectoryColor;
            _trajectoryLine.endColor = new Color(trajectoryColor.r, trajectoryColor.g, trajectoryColor.b, trajectoryColor.a * 0.25f);
            _trajectoryLine.enabled = false;
        }

        private void OnDisable()
        {
            if (_trajectoryLine != null) _trajectoryLine.enabled = false;
        }

        private void Update()
        {
            switch (_state)
            {
                case State.Patrol:
                    UpdatePatrol();
                    break;
                case State.Windup:
                    _stateTimer -= Time.deltaTime;
                    UpdateThrowTrajectory();
                    if (_stateTimer <= 0f)
                    {
                        ExecuteAttack();
                    }
                    break;
                case State.Cooldown:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Patrol;
                    }
                    break;
                case State.Defeated:
                    if (Mathf.Abs(_koSlideVelX) > 0.01f)
                    {
                        float dx = _koSlideVelX * Time.deltaTime;
                        Vector2 from = (Vector2)transform.position + Vector2.up * 0.8f;
                        if (!HasSolidObstacleBetween(from, from + new Vector2(dx + Mathf.Sign(_koSlideVelX) * 0.55f, 0f), out _))
                        {
                            transform.Translate(dx, 0f, 0f);
                        }
                        else
                        {
                            _koSlideVelX = 0f;
                        }
                        _koSlideVelX = Mathf.MoveTowards(_koSlideVelX, 0f, 16f * Time.deltaTime);
                    }
                    break;
            }
        }

        private void UpdatePatrol()
        {
            if (patrolRange > 0.05f)
            {
                if (_patrolPauseTimer > 0f)
                {
                    _patrolPauseTimer -= Time.deltaTime;
                }
                else
                {
                    float minX = _startPos.x - patrolRange;
                    float maxX = _startPos.x + patrolRange;
                    float nextX = transform.position.x + _patrolDir * moveSpeed * Time.deltaTime;
                    Vector2 chest = (Vector2)transform.position + Vector2.up * 0.8f;

                    if (HasSolidObstacleBetween(chest, chest + new Vector2(_patrolDir * 0.75f, 0f), out _))
                    {
                        _patrolDir = -_patrolDir;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else if (nextX >= maxX)
                    {
                        transform.position = new Vector3(maxX, transform.position.y, transform.position.z);
                        _patrolDir = -1;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else if (nextX <= minX)
                    {
                        transform.position = new Vector3(minX, transform.position.y, transform.position.z);
                        _patrolDir = 1;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else
                    {
                        transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                    }
                }
            }

            float detectRange = axeProjectilePrefab != null ? throwRange : attackRange;
            if (playerTorso != null)
            {
                float dist = Vector2.Distance(transform.position, playerTorso.position);
                if (dist <= detectRange)
                {
                    int targetDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                    Vector2 origin = GetThrowOrigin(targetDir);
                    if (HasSolidObstacleBetween(origin, playerTorso.position, out _))
                    {
                        return;
                    }

                    _patrolDir = targetDir;
                    _isThrowWindup = axeProjectilePrefab != null && dist > attackRange;
                    Vector2 aim = (Vector2)playerTorso.position - origin;
                    _lockedThrowDir = aim.sqrMagnitude > 0.001f ? aim.normalized : new Vector2(_patrolDir, 0f);
                    _state = State.Windup;
                    _stateTimer = windupDuration;
                    if (_sprite != null && !_hasAnimator) _sprite.color = Color.yellow;
                    UpdateThrowTrajectory();
                    OnWindupStarted?.Invoke(_isThrowWindup);
                }
            }
        }

        private void ExecuteAttack()
        {
            if (_sprite != null && !_hasAnimator) _sprite.color = _baseColor;
            if (_trajectoryLine != null) _trajectoryLine.enabled = false;
            bool wasThrowWindup = _isThrowWindup;
            _isThrowWindup = false;

            if (playerTorso != null)
            {
                float dist = Vector2.Distance(transform.position, playerTorso.position);
                Vector2 dir = ((Vector2)playerTorso.position - (Vector2)transform.position).normalized;
                if (!wasThrowWindup && dist <= attackRange * 1.2f)
                {
                    OnAttack?.Invoke();
                    if (!HasSolidObstacleBetween(GetThrowOrigin(_patrolDir), playerTorso.position, out _)
                        && playerTorso.TryGetComponent(out IDamageable target))
                    {
                        target.TakeDamage(1f, dir);
                    }
                }
                else if (axeProjectilePrefab != null && (wasThrowWindup || dist <= throwRange * 1.2f))
                {
                    Vector2 spawnPos = GetThrowOrigin(_patrolDir);
                    var go = Instantiate(axeProjectilePrefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity);
                    if (go.TryGetComponent(out AxeProjectile proj))
                    {
                        proj.Initialize(_lockedThrowDir);
                    }
                    OnThrow?.Invoke();
                }
                else
                {
                    OnAttack?.Invoke();
                }
            }
            else
            {
                OnAttack?.Invoke();
            }

            _state = State.Cooldown;
            _stateTimer = attackCooldown;
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_state == State.Defeated) return;

            _currentHp -= amount;
            Debug.Log($"[AxeLumberjack] Kena pukul {amount:F1} | Sisa HP: {Mathf.Max(0f, _currentHp):F1}");

            if (_currentHp <= 0f)
            {
                _state = State.Defeated;
                _isThrowWindup = false;
                if (_trajectoryLine != null) _trajectoryLine.enabled = false;
                var col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                if (_sprite != null)
                {
                    _sprite.sortingOrder = 2;
                    _sprite.color = _baseColor;
                }
                _koSlideVelX = (Mathf.Abs(hitNormal.x) > 0.1f ? Mathf.Sign(hitNormal.x) : -_patrolDir) * 3.8f;
                if (_hitFlashRoutine != null) { StopCoroutine(_hitFlashRoutine); _hitFlashRoutine = null; }
                GameJuice.Play(SfxId.KoBoom, 0.8f);
                GameJuice.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.68f, 0.25f, 1f), 16, 6.5f, 0.18f);
                if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
                {
                    camFollow.Shake(0.24f, 0.14f);
                }
                StyleTracker.RecordEnemyDefeated();
                OnDefeated?.Invoke();
                return;
            }

            if (_state == State.Windup)
            {
                _state = State.Cooldown;
                _stateTimer = 0.5f;
                _isThrowWindup = false;
                if (_trajectoryLine != null) _trajectoryLine.enabled = false;
                if (_sprite != null && !_hasAnimator) _sprite.color = _baseColor;
            }

            if (Mathf.Abs(hitNormal.x) > 0.1f)
            {
                float nudge = Mathf.Sign(hitNormal.x) * 0.45f;
                Vector2 from = (Vector2)transform.position + Vector2.up * 0.8f;
                if (!HasSolidObstacleBetween(from, from + new Vector2(nudge + Mathf.Sign(hitNormal.x) * 0.55f, 0f), out _))
                {
                    transform.Translate(nudge, 0f, 0f);
                }
            }
            if (_sprite != null)
            {
                if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
                _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
            }
            GameJuice.Burst(transform.position + Vector3.up * 1.1f, new Color(1f, 0.9f, 0.5f, 1f), 7, 4.5f, 0.14f);
            OnHurt?.Invoke();
        }

        private IEnumerator HitFlashRoutine()
        {
            if (_sprite != null) _sprite.color = new Color(1f, 0.55f, 0.4f, 1f);
            yield return new WaitForSeconds(0.09f);
            if (_sprite != null && _state != State.Defeated) _sprite.color = _baseColor;
            _hitFlashRoutine = null;
        }

        private Vector2 GetThrowOrigin(int dir)
        {
            return (Vector2)transform.position + new Vector2(dir * throwSpawnOffset.x, throwSpawnOffset.y);
        }

        private void UpdateThrowTrajectory()
        {
            if (_trajectoryLine == null) return;
            if (!_isThrowWindup || playerTorso == null)
            {
                _trajectoryLine.enabled = false;
                return;
            }

            if (_stateTimer > aimLockBeforeThrow)
            {
                _patrolDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                Vector2 aim = (Vector2)playerTorso.position - GetThrowOrigin(_patrolDir);
                if (aim.sqrMagnitude > 0.001f)
                {
                    _lockedThrowDir = aim.normalized;
                }
            }

            Vector2 origin = GetThrowOrigin(_patrolDir);
            Vector2 maxEnd = origin + _lockedThrowDir * (throwRange * 1.25f);
            Vector2 endPoint = HasSolidObstacleBetween(origin, maxEnd, out Vector2 hitPoint) ? hitPoint : maxEnd;

            bool locked = _stateTimer <= aimLockBeforeThrow;
            Color c = locked
                ? Color.Lerp(trajectoryColor, Color.white, 0.45f + 0.35f * Mathf.Sin(Time.time * 28f))
                : trajectoryColor;

            _trajectoryLine.enabled = true;
            _trajectoryLine.startColor = c;
            _trajectoryLine.endColor = new Color(c.r, c.g, c.b, c.a * 0.25f);
            _trajectoryLine.SetPosition(0, new Vector3(origin.x, origin.y, 0f));
            _trajectoryLine.SetPosition(1, new Vector3(endPoint.x, endPoint.y, 0f));
        }

        private bool HasSolidObstacleBetween(Vector2 from, Vector2 to, out Vector2 hitPoint)
        {
            hitPoint = to;
            if (_groundLayer < 0) return false;

            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.01f) return false;

            int count = Physics2D.Raycast(from, delta / dist, _groundFilter, _losHits, dist);
            float closestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _losHits[i].collider;
                if (col == null || col.usedByEffector || col.GetComponent<PlatformEffector2D>() != null)
                {
                    continue;
                }

                if (_losHits[i].distance < closestDist)
                {
                    closestDist = _losHits[i].distance;
                    hitPoint = _losHits[i].point;
                    found = true;
                }
            }
            return found;
        }
    }
}
