using System.Collections;
using UnityEngine;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    [RequireComponent(typeof(Collider2D))]
    public class AxeLumberjack : MonoBehaviour, IDamageable, IKnockbackable, IPythonTarget
    {
        private enum State { Patrol, Chase, Windup, Cooldown, Defeated }

        [Header("Stats")]
        [SerializeField] private float maxHp = 60f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float patrolRange = 3f;
        [SerializeField] private float patrolPauseDuration = 0.45f;

        [Header("Smart Chase")]
        [SerializeField] private float chaseRange = 13.5f;
        [SerializeField] private float chaseSpeed = 3.6f;
        [SerializeField] private float maxChaseDistanceFromSpawn = 16.0f;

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
        public bool IsMoving => (_state == State.Patrol && patrolRange > 0.05f && _patrolPauseTimer <= 0f)
                             || (_state == State.Chase && _patrolPauseTimer <= 0f);
        public bool IsWindingUp => _state == State.Windup;
        public bool IsDefeated => _state == State.Defeated;
        public bool IsThrowWindup => _isThrowWindup;
        public int PatrolDir => _patrolDir;

        public bool IsHeavyTarget => false;
        public bool CanBePythonTargeted => _state != State.Defeated;
        public Vector2 GetPythonAnchorWorld() => (Vector2)transform.position + Vector2.up * 1.15f;

        public void OnPythonPulled(Vector2 pullTargetWorld, float stunDuration)
        {
            if (_state == State.Defeated) return;
            EnemyCombatHelper.ReleaseAttackSlot(this);
            _isThrowWindup = false;
            if (_trajectoryLine != null) _trajectoryLine.enabled = false;
            _pullTarget = pullTargetWorld;
            _pullTimer = 0.22f;
            if (pullTargetWorld.y < transform.position.y - 0.35f)
            {
                _dropThroughUntil = Time.time + 0.55f;
                _fallVelY = Mathf.Min(_fallVelY, -4.0f);
            }
            _state = State.Cooldown;
            _stateTimer = Mathf.Max(_stateTimer, stunDuration);
            _patrolPauseTimer = 0f;
            if (_sprite != null)
            {
                if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
                _sprite.color = new Color(0.45f, 1f, 0.78f, 1f);
                _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
            }
        }

        public void OnPythonZipped() { }

        public void ReceiveGroupAlert()
        {
            if (_state == State.Defeated || playerTorso == null) return;
            _groupAlertUntil = Time.time + 6.0f;
            if (Time.time > _lastAlertPopTime + 3.5f)
            {
                _lastAlertPopTime = Time.time;
                EnemyCombatHelper.SpawnAlertMarker(transform.position + Vector3.up * 2.5f);
            }
            if (_state == State.Patrol)
            {
                _patrolDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                _patrolPauseTimer = 0f;
                _state = State.Chase;
            }
        }

        private SpriteRenderer _sprite;
        private bool _hasAnimator;
        private Color _baseColor;
        private State _state = State.Patrol;
        private Vector2 _startPos;
        private Vector2 _initialSpawnPos;
        private float _currentHp;
        private float _stateTimer;
        private int _patrolDir = 1;
        private float _patrolPauseTimer;
        private LineRenderer _trajectoryLine;
        private Vector2 _lockedThrowDir = Vector2.right;
        private bool _isThrowWindup;
        private float _koSlideVelX;
        private float _fallVelY;
        private float _dominoTimer;
        private float _pullTimer;
        private Vector2 _pullTarget;
        private float _dropThroughUntil;
        private float _flinchTimer;
        private float _groupAlertUntil;
        private float _lastAlertPopTime;
        private Coroutine _hitFlashRoutine;
        private int _groundLayer;
        private int _enemyLayer;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _losHits = new RaycastHit2D[4];
        private readonly Collider2D[] _dominoHits = new Collider2D[8];
        private readonly GameObject[] _dominoHitObjs = new GameObject[4];
        private int _dominoHitIdCount;

        private void Awake()
        {
            maxHp = Mathf.Round(maxHp * GameDifficulty.EnemyHpMultiplier);
            moveSpeed *= GameDifficulty.EnemySpeedMultiplier;
            chaseSpeed *= GameDifficulty.EnemySpeedMultiplier;
            attackCooldown *= GameDifficulty.EnemyCooldownMultiplier;
            _currentHp = maxHp;
            _startPos = transform.position;
            _initialSpawnPos = transform.position;
            _sprite = GetComponentInChildren<SpriteRenderer>();
            var anim = GetComponentInChildren<Animator>();
            _hasAnimator = anim != null && anim.runtimeAnimatorController != null;
            if (_sprite != null)
            {
                _baseColor = _sprite.color;
            }

            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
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

        public void ResetToSpawnIfAheadOf(float minX)
        {
            if (_initialSpawnPos.x < minX) return;
            gameObject.SetActive(true);
            if (_hitFlashRoutine != null) { StopCoroutine(_hitFlashRoutine); _hitFlashRoutine = null; }
            EnemyCombatHelper.ReleaseAttackSlot(this);
            transform.position = new Vector3(_initialSpawnPos.x, _initialSpawnPos.y, transform.position.z);
            _startPos = _initialSpawnPos;
            _currentHp = maxHp;
            _state = State.Patrol;
            _stateTimer = 0f;
            _isThrowWindup = false;
            _koSlideVelX = 0f;
            _fallVelY = 0f;
            _dominoTimer = 0f;
            _dominoHitIdCount = 0;
            _pullTimer = 0f;
            _dropThroughUntil = 0f;
            _flinchTimer = 0f;
            _groupAlertUntil = 0f;
            _patrolPauseTimer = 0f;
            if (_trajectoryLine != null) _trajectoryLine.enabled = false;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
            if (_sprite != null)
            {
                _sprite.color = _baseColor;
                _sprite.sortingOrder = 5;
            }
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.Rebind();
                anim.Update(0f);
            }
        }

        private void OnDisable()
        {
            EnemyCombatHelper.ReleaseAttackSlot(this);
            if (_trajectoryLine != null) _trajectoryLine.enabled = false;
        }

        private void Update()
        {
            bool pulling = _pullTimer > 0f && _state != State.Defeated;
            if (pulling)
            {
                EnemyCombatHelper.StepPythonPull(this, _groundFilter, _losHits, _pullTarget, ref _pullTimer);
            }

            if (_dominoTimer > 0f && Mathf.Abs(_koSlideVelX) > 0.1f)
            {
                UpdateDominoSlide();
            }

            bool airborne;
            if (pulling)
            {
                airborne = true;
            }
            else
            {
                float fallKillY = Mathf.Min(_startPos.y - 8.5f, -5.5f);
                bool ignoreOneWay = _state != State.Defeated && Time.time < _dropThroughUntil && transform.position.y > _pullTarget.y + 0.25f;
                airborne = EnemyCombatHelper.StepVerticalGravity(
                    this,
                    _groundFilter,
                    _losHits,
                    _dominoHits,
                    ref _fallVelY,
                    _state != State.Defeated,
                    fallKillY,
                    (dmg, norm) => TakeDamage(dmg, norm),
                    out bool justLanded,
                    ignoreOneWay);
                if (justLanded && _state != State.Defeated)
                {
                    _startPos = transform.position;
                }
            }
            if (airborne && _state != State.Defeated) return;

            if (_flinchTimer > 0f && _state != State.Defeated)
            {
                _flinchTimer -= Time.deltaTime;
                return;
            }

            switch (_state)
            {
                case State.Patrol:
                    UpdatePatrol();
                    break;
                case State.Chase:
                    UpdateChase();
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
                        if (!EnemyCombatHelper.HasSolidWallAhead(transform.position, _koSlideVelX >= 0f ? 1 : -1, Mathf.Abs(dx) + 0.55f, _groundFilter, _losHits))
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

        public void ApplyHeavyKnockback(Vector2 velocity, float dominoDuration, bool interruptHeavy = false)
        {
            if (_state == State.Defeated)
            {
                if (Mathf.Abs(velocity.x) > Mathf.Abs(_koSlideVelX)) _koSlideVelX = velocity.x;
                _dominoTimer = Mathf.Max(_dominoTimer, dominoDuration);
                _dominoHitIdCount = 0;
                return;
            }

            if (_state == State.Windup)
            {
                _isThrowWindup = false;
                if (_trajectoryLine != null) _trajectoryLine.enabled = false;
                if (_sprite != null && !_hasAnimator) _sprite.color = _baseColor;
            }

            _state = State.Cooldown;
            _stateTimer = Mathf.Max(_stateTimer, dominoDuration + 0.15f);
            _koSlideVelX = velocity.x;
            _dominoTimer = Mathf.Max(_dominoTimer, dominoDuration);
            _dominoHitIdCount = 0;
        }

        private void UpdateDominoSlide()
        {
            bool alive = _state != State.Defeated;
            bool blockedWall = EnemyCombatHelper.StepDominoSlide(
                this,
                _enemyLayer,
                _groundFilter,
                _losHits,
                _dominoHits,
                _dominoHitObjs,
                ref _dominoHitIdCount,
                ref _koSlideVelX,
                ref _dominoTimer,
                alive,
                65f,
                15f,
                (dmg, norm) => TakeDamage(dmg, norm));

            if (blockedWall) _koSlideVelX = 0f;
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

                    if (HasSolidObstacleBetween(chest, chest + new Vector2(_patrolDir * 0.75f, 0f), out _)
                        || !EnemyCombatHelper.HasSolidGroundAhead(transform.position, _patrolDir, _groundLayer, _groundFilter, _losHits))
                    {
                        _patrolDir = -_patrolDir;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else if (_patrolDir > 0 && nextX >= maxX)
                    {
                        if (transform.position.x < maxX)
                            transform.position = new Vector3(maxX, transform.position.y, transform.position.z);
                        _patrolDir = -1;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else if (_patrolDir < 0 && nextX <= minX)
                    {
                        if (transform.position.x > minX)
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

            if (playerTorso != null)
            {
                float dx = playerTorso.position.x - transform.position.x;
                float dy = Mathf.Abs(playerTorso.position.y - transform.position.y);
                float dist = Vector2.Distance(transform.position, playerTorso.position);
                float detectRange = axeProjectilePrefab != null ? throwRange : attackRange;
                int targetDir = dx >= 0f ? 1 : -1;
                Vector2 origin = GetThrowOrigin(targetDir);

                if (dist <= detectRange && !HasSolidObstacleBetween(origin, playerTorso.position, out _))
                {
                    if (EnemyCombatHelper.TryClaimAttackSlot(this))
                    {
                        EnemyCombatHelper.BroadcastAlert(transform.position, 10.5f, _enemyLayer, _dominoHits, gameObject);
                        StartWindupAgainstPlayer(targetDir, origin, dist);
                        return;
                    }
                }

                float effChaseRange = Mathf.Max(chaseRange, 14.5f);
                float effMaxChaseDist = Mathf.Max(maxChaseDistanceFromSpawn, 24.0f);
                bool alerted = Time.time < _groupAlertUntil;
                if ((alerted || Mathf.Abs(dx) <= effChaseRange)
                    && dy <= (alerted ? 4.2f : 3.2f)
                    && Mathf.Abs(transform.position.x - _startPos.x) <= effMaxChaseDist
                    && !HasSolidObstacleBetween(origin, playerTorso.position, out _))
                {
                    _patrolDir = targetDir;
                    _patrolPauseTimer = 0f;
                    _state = State.Chase;
                    if (!alerted)
                    {
                        EnemyCombatHelper.BroadcastAlert(transform.position, 10.5f, _enemyLayer, _dominoHits, gameObject);
                    }
                }
            }
        }

        private void UpdateChase()
        {
            if (playerTorso == null)
            {
                _state = State.Patrol;
                return;
            }

            float dx = playerTorso.position.x - transform.position.x;
            float dy = Mathf.Abs(playerTorso.position.y - transform.position.y);
            float dist = Vector2.Distance(transform.position, playerTorso.position);
            float effChaseSpeed = Mathf.Max(chaseSpeed, 5.2f * GameDifficulty.EnemySpeedMultiplier);
            float effChaseRange = Mathf.Max(chaseRange, 14.5f);
            float effMaxChaseDist = Mathf.Max(maxChaseDistanceFromSpawn, 24.0f);
            bool alerted = Time.time < _groupAlertUntil;
            if (!alerted && (Mathf.Abs(dx) > effChaseRange * 1.35f || dy > 4.5f || Mathf.Abs(transform.position.x - _startPos.x) > effMaxChaseDist + 1.5f))
            {
                _patrolPauseTimer = patrolPauseDuration;
                _state = State.Patrol;
                return;
            }

            int targetDir = dx >= 0f ? 1 : -1;
            _patrolDir = targetDir;
            Vector2 origin = GetThrowOrigin(targetDir);
            bool clearLos = !HasSolidObstacleBetween(origin, playerTorso.position, out _);

            if (dist <= attackRange && clearLos && EnemyCombatHelper.TryClaimAttackSlot(this))
            {
                StartWindupAgainstPlayer(targetDir, origin, dist);
                return;
            }

            if (axeProjectilePrefab != null && dist <= throwRange && dist > attackRange * 1.35f && clearLos && EnemyCombatHelper.TryClaimAttackSlot(this))
            {
                StartWindupAgainstPlayer(targetDir, origin, dist);
                return;
            }

            Vector2 chest = (Vector2)transform.position + Vector2.up * 0.8f;
            float sepX = EnemyCombatHelper.ComputeSeparationX(this, _enemyLayer, _dominoHits);
            float desiredVx = (Mathf.Abs(dx) > attackRange * 0.72f ? targetDir * effChaseSpeed : 0f) + sepX;
            if (Mathf.Abs(desiredVx) > 0.1f)
            {
                int moveDir = desiredVx >= 0f ? 1 : -1;
                bool canStep = !HasSolidObstacleBetween(chest, chest + new Vector2(moveDir * 0.85f, 0f), out _)
                            && EnemyCombatHelper.HasSolidGroundAhead(transform.position, moveDir, _groundLayer, _groundFilter, _losHits)
                            && !EnemyCombatHelper.HasHazardAhead(chest, moveDir, _dominoHits);
                if (canStep)
                {
                    _patrolPauseTimer = 0f;
                    float rawNextX = transform.position.x + desiredVx * Time.deltaTime;
                    float minLeash = _startPos.x - effMaxChaseDist;
                    float maxLeash = _startPos.x + effMaxChaseDist;
                    float nextX = rawNextX;
                    if (desiredVx > 0f && transform.position.x <= maxLeash) nextX = Mathf.Min(rawNextX, maxLeash);
                    else if (desiredVx < 0f && transform.position.x >= minLeash) nextX = Mathf.Max(rawNextX, minLeash);
                    transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                    return;
                }
            }

            _patrolPauseTimer = 0.1f;
            if (axeProjectilePrefab != null && dist <= throwRange * 1.15f && clearLos && EnemyCombatHelper.TryClaimAttackSlot(this))
            {
                StartWindupAgainstPlayer(targetDir, origin, dist);
            }
        }

        private void StartWindupAgainstPlayer(int targetDir, Vector2 origin, float dist)
        {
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

        private void ExecuteAttack()
        {
            EnemyCombatHelper.ReleaseAttackSlot(this);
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
                    Vector2 chest = (Vector2)transform.position + Vector2.up * 0.8f;
                    if (!HasSolidObstacleBetween(chest, chest + new Vector2(_patrolDir * 0.9f, 0f), out _)
                        && EnemyCombatHelper.HasSolidGroundAhead(transform.position, _patrolDir, _groundLayer, _groundFilter, _losHits))
                    {
                        transform.Translate(_patrolDir * 0.45f, 0f, 0f);
                    }
                    OnAttack?.Invoke();
                    GameJuice.Play(SfxId.EnAxeSwing, 0.78f, 0.02f);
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
                    GameJuice.Play(SfxId.EnAxeThrow, 0.78f, 0.02f);
                }
                else
                {
                    OnAttack?.Invoke();
                    GameJuice.Play(SfxId.EnAxeSwing, 0.78f, 0.02f);
                }
            }
            else
            {
                OnAttack?.Invoke();
                GameJuice.Play(SfxId.EnAxeSwing, 0.78f, 0.02f);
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
                EnemyCombatHelper.ReleaseAttackSlot(this);
                _state = State.Defeated;
                _pullTimer = 0f;
                _dropThroughUntil = 0f;
                _isThrowWindup = false;
                if (_trajectoryLine != null) _trajectoryLine.enabled = false;
                var col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                if (_sprite != null)
                {
                    _sprite.sortingOrder = 2;
                    _sprite.color = _baseColor;
                }
                float knockSpeed = (Mathf.Abs(hitNormal.x) > 0.1f ? Mathf.Sign(hitNormal.x) : -_patrolDir) * 3.8f;
                if (_dominoTimer <= 0f || Mathf.Abs(knockSpeed) > Mathf.Abs(_koSlideVelX))
                {
                    _koSlideVelX = knockSpeed;
                }
                if (_hitFlashRoutine != null) { StopCoroutine(_hitFlashRoutine); _hitFlashRoutine = null; }
                GameJuice.Play(SfxId.EnKo, 0.85f, 0.02f);
                GameJuice.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.68f, 0.25f, 1f), 16, 6.5f, 0.18f);
                if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
                {
                    camFollow.Shake(0.24f, 0.14f);
                }
                StyleTracker.RecordEnemyDefeated();
                OnDefeated?.Invoke();
                return;
            }

            _flinchTimer = 0.16f;
            EnemyCombatHelper.BroadcastAlert(transform.position, 10.5f, _enemyLayer, _dominoHits, gameObject);

            if (_state == State.Windup)
            {
                EnemyCombatHelper.ReleaseAttackSlot(this);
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

    internal static class EnemyCombatHelper
    {
        private static readonly ContactFilter2D AllOverlapFilter = new ContactFilter2D { useTriggers = true, useLayerMask = false };

        public static bool HasSolidGroundAhead(Vector2 feetPos, int dirX, int groundLayer, ContactFilter2D groundFilter, RaycastHit2D[] hits)
        {
            if (groundLayer < 0) return true;
            Vector2 probe = feetPos + new Vector2(dirX * 0.78f, 0.35f);
            int count = Physics2D.Raycast(probe, Vector2.down, groundFilter, hits, 1.45f);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider != null) return true;
            }
            return false;
        }

        public static bool HasHazardAhead(Vector2 chestPos, int dirX, Collider2D[] buffer)
        {
            int count = Physics2D.OverlapCircle(chestPos + new Vector2(dirX * 0.75f, -0.55f), 0.55f, AllOverlapFilter, buffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = buffer[i];
                if (col == null) continue;
                if (col.GetComponent<Hazard>() != null || col.GetComponent<TimedFirePool>() != null) return true;
            }
            return false;
        }

        public static bool HasSolidWallAhead(Vector2 feetPos, int dirX, float dist, ContactFilter2D groundFilter, RaycastHit2D[] rayHits)
        {
            if (!groundFilter.useLayerMask || dist <= 0.001f) return false;
            Vector2 dir = new Vector2(dirX >= 0 ? 1f : -1f, 0f);
            for (int row = 0; row < 2; row++)
            {
                Vector2 origin = feetPos + Vector2.up * (row == 0 ? 0.35f : 0.95f);
                int wCount = Physics2D.Raycast(origin, dir, groundFilter, rayHits, dist);
                for (int i = 0; i < wCount; i++)
                {
                    Collider2D wc = rayHits[i].collider;
                    if (wc != null && !wc.usedByEffector && wc.GetComponent<PlatformEffector2D>() == null)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool StepDominoSlide(
            Component self,
            int enemyLayer,
            ContactFilter2D groundFilter,
            RaycastHit2D[] rayHits,
            Collider2D[] overlapHits,
            GameObject[] hitObjects,
            ref int hitObjectCount,
            ref float slideVelX,
            ref float dominoTimer,
            bool alive,
            float hazardKillDmg,
            float wallSlamDmg,
            System.Action<float, Vector2> applyDamageToSelf)
        {
            dominoTimer = Mathf.Max(0f, dominoTimer - Time.deltaTime);
            float moveSign = Mathf.Sign(slideVelX);
            float dx = slideVelX * Time.deltaTime;
            Vector2 chest = (Vector2)self.transform.position + Vector2.up * 1.05f;

            // Check wall collision during heavy slide
            bool hitWall = HasSolidWallAhead(self.transform.position, (int)moveSign, Mathf.Abs(dx) + 0.62f, groundFilter, rayHits);

            if (hitWall)
            {
                dominoTimer = 0f;
                slideVelX = 0f;
                if (alive && wallSlamDmg > 0f)
                {
                    GameJuice.Play(SfxId.EnvWoodBreak, 0.78f, 0.02f);
                    GameJuice.Burst(chest + new Vector2(moveSign * 0.45f, 0f), new Color(1f, 0.85f, 0.45f, 1f), 9, 4.8f, 0.14f);
                    applyDamageToSelf?.Invoke(wallSlamDmg, new Vector2(-moveSign, 0.2f));
                }
                return true;
            }

            self.transform.Translate(dx, 0f, 0f, Space.World);
            slideVelX = Mathf.MoveTowards(slideVelX, 0f, 22f * Time.deltaTime);

            int count = Physics2D.OverlapCircle(chest, 0.95f, AllOverlapFilter, overlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = overlapHits[i];
                if (col == null || col.gameObject == self.gameObject) continue;

                if (alive && (col.GetComponent<Hazard>() != null || col.GetComponent<TimedFirePool>() != null))
                {
                    dominoTimer = 0f;
                    slideVelX = 0f;
                    GameJuice.Play(SfxId.EnKo, 0.85f, 0.02f);
                    GameJuice.Burst(chest, new Color(1f, 0.42f, 0.17f, 1f), 14, 6.5f, 0.18f);
                    StyleTracker.RecordStyle("BAKAR BALIK!", 250, "hazard_kill", (Vector3)chest + Vector3.up * 0.9f);
                    applyDamageToSelf?.Invoke(hazardKillDmg, new Vector2(-moveSign, 0.4f));
                    return false;
                }

                if (col.gameObject.layer != enemyLayer) continue;
                GameObject targetGo = col.gameObject;
                bool seen = false;
                for (int k = 0; k < hitObjectCount; k++)
                {
                    if (hitObjects[k] == targetGo) { seen = true; break; }
                }
                if (seen || !IsLivingEnemyActor(col)) continue;

                if (hitObjectCount < hitObjects.Length) hitObjects[hitObjectCount++] = targetGo;
                if (col.TryGetComponent(out IDamageable otherDmg))
                {
                    otherDmg.TakeDamage(25f, new Vector2(moveSign, 0.15f).normalized);
                }
                if (col.TryGetComponent(out IKnockbackable otherKb))
                {
                    otherKb.ApplyHeavyKnockback(new Vector2(moveSign * 10.5f, 0f), 0.35f, interruptHeavy: false);
                }
                GameJuice.Play(SfxId.EnKo, 0.85f, 0.02f);
                GameJuice.Burst(col.transform.position + Vector3.up * 1.1f, new Color(1f, 0.85f, 0.35f, 1f), 12, 6f, 0.16f);
                StyleTracker.RecordStyle("DOMINO!", 200, "domino", col.transform.position + Vector3.up * 1.8f);
            }

            return false;
        }

        public static bool StepVerticalGravity(
            Component self,
            ContactFilter2D groundFilter,
            RaycastHit2D[] rayHits,
            Collider2D[] overlapHits,
            ref float fallVelY,
            bool alive,
            float fallKillY,
            System.Action<float, Vector2> killSelf,
            out bool justLanded,
            bool ignoreOneWay = false)
        {
            justLanded = false;
            if (!groundFilter.useLayerMask) return false;

            float dt = Time.deltaTime;
            Vector3 pos = self.transform.position;
            bool wasFalling = fallVelY < -0.5f;

            float rayDist = Mathf.Max(1.05f, Mathf.Abs(fallVelY) * dt + 1.00f);
            int count = Physics2D.Raycast((Vector2)pos + Vector2.up * 0.95f, Vector2.down, groundFilter, rayHits, rayDist);
            bool found = false;
            float closestDist = float.MaxValue;
            Vector2 closestPoint = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = rayHits[i];
                if (hit.collider == null) continue;
                bool isOneWay = hit.collider.usedByEffector || hit.collider.GetComponent<PlatformEffector2D>() != null;
                if (ignoreOneWay && isOneWay) continue;
                float maxSnapUp = isOneWay ? 0.18f : 0.70f;
                if (hit.point.y > pos.y + maxSnapUp) continue;
                if (hit.distance > 0.001f && hit.normal.y > 0.5f && hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    closestPoint = hit.point;
                    found = true;
                }
            }

            if (found && fallVelY <= 0f)
            {
                pos.y = closestPoint.y;
                self.transform.position = pos;
                if (wasFalling) justLanded = true;
                fallVelY = 0f;
                return false;
            }

            fallVelY = Mathf.Max(fallVelY - 28f * dt, -22f);
            pos.y += fallVelY * dt;
            self.transform.position = pos;

            if (alive)
            {
                Vector2 chest = (Vector2)pos + Vector2.up * 0.9f;
                int overlapCount = Physics2D.OverlapCircle(chest, 0.75f, AllOverlapFilter, overlapHits);
                for (int i = 0; i < overlapCount; i++)
                {
                    Collider2D col = overlapHits[i];
                    if (col == null || col.gameObject == self.gameObject) continue;
                    if (col.GetComponent<Hazard>() != null || col.GetComponent<TimedFirePool>() != null)
                    {
                        GameJuice.Play(SfxId.EnKo, 0.85f, 0.02f);
                        GameJuice.Burst(chest, new Color(1f, 0.42f, 0.17f, 1f), 14, 6.5f, 0.18f);
                        StyleTracker.RecordStyle("BAKAR BALIK!", 250, "hazard_kill", (Vector3)chest + Vector3.up * 0.9f);
                        killSelf?.Invoke(999f, Vector2.down);
                        return true;
                    }
                }

                if (pos.y < fallKillY)
                {
                    GameJuice.Play(SfxId.EnKo, 0.85f, 0.02f);
                    StyleTracker.RecordStyle("JATUH JURANG!", 250, "ring_out", pos + Vector3.up * 1.6f);
                    killSelf?.Invoke(999f, Vector2.down);
                }
            }
            else if (pos.y < fallKillY - 4f)
            {
                self.gameObject.SetActive(false);
            }

            return true;
        }

        private static bool IsLivingEnemyActor(Collider2D col)
        {
            if (col.TryGetComponent(out AxeLumberjack a)) return !a.IsDefeated;
            if (col.TryGetComponent(out TorchLogger t)) return !t.IsDefeated;
            if (col.TryGetComponent(out ChainsawLogger c)) return !c.IsDefeated;
            if (col.TryGetComponent(out NetTrapper n)) return !n.IsDefeated;
            if (col.TryGetComponent(out ArsonistBoss b)) return !b.IsDefeated;
            return false;
        }

        private static readonly Component[] AttackSlots = new Component[2];
        private static readonly float[] AttackSlotExpiry = new float[2];
        private static Sprite _alertSprite;
        private static Texture2D _alertTex;

        public static void StepPythonPull(
            Component self,
            ContactFilter2D groundFilter,
            RaycastHit2D[] rayHits,
            Vector2 targetPos,
            ref float pullTimer)
        {
            float dt = Time.deltaTime;
            pullTimer = Mathf.Max(0f, pullTimer - dt);
            Vector2 pos = self.transform.position;
            Vector2 delta = targetPos - pos;
            float dist = delta.magnitude;
            if (dist <= 0.25f)
            {
                pullTimer = 0f;
                return;
            }

            float step = Mathf.Min(dist, 24f * dt);
            Vector2 dir = delta / dist;
            float moveX = dir.x * step;
            float moveY = dir.y * step;

            if (groundFilter.useLayerMask && Mathf.Abs(moveX) > 0.001f)
            {
                if (HasSolidWallAhead(pos, moveX >= 0f ? 1 : -1, Mathf.Abs(moveX) + 0.5f, groundFilter, rayHits))
                {
                    if (dir.y < -0.15f)
                    {
                        moveX = 0f;
                    }
                    else
                    {
                        pullTimer = 0f;
                        return;
                    }
                }
            }

            float nextY = pos.y + moveY;
            if (groundFilter.useLayerMask && moveY < -0.001f)
            {
                int floorHits = Physics2D.Raycast(pos + Vector2.up * 0.55f, Vector2.down, groundFilter, rayHits, Mathf.Abs(moveY) + 0.60f);
                bool foundSolidFloor = false;
                float floorY = float.MinValue;
                for (int i = 0; i < floorHits; i++)
                {
                    RaycastHit2D fh = rayHits[i];
                    Collider2D wc = fh.collider;
                    if (wc == null || wc.usedByEffector || wc.GetComponent<PlatformEffector2D>() != null) continue;
                    if (fh.normal.y > 0.5f && fh.point.y <= pos.y + 0.35f && fh.point.y > floorY)
                    {
                        floorY = fh.point.y;
                        foundSolidFloor = true;
                    }
                }
                if (foundSolidFloor && nextY < floorY)
                {
                    nextY = floorY;
                }
            }

            self.transform.position = new Vector3(pos.x + moveX, nextY, self.transform.position.z);
        }

        public static void RespawnEnemiesAheadOf(float checkpointX)
        {
            float minX = checkpointX - 1.0f;
            foreach (var a in Object.FindObjectsByType<AxeLumberjack>(FindObjectsInactive.Include))
            {
                if (a != null) a.ResetToSpawnIfAheadOf(minX);
            }
            foreach (var t in Object.FindObjectsByType<TorchLogger>(FindObjectsInactive.Include))
            {
                if (t != null) t.ResetToSpawnIfAheadOf(minX);
            }
            foreach (var c in Object.FindObjectsByType<ChainsawLogger>(FindObjectsInactive.Include))
            {
                if (c != null) c.ResetToSpawnIfAheadOf(minX);
            }
            foreach (var n in Object.FindObjectsByType<NetTrapper>(FindObjectsInactive.Include))
            {
                if (n != null) n.ResetToSpawnIfAheadOf(minX);
            }
        }

        public static void BroadcastAlert(Vector2 origin, float radius, int enemyLayer, Collider2D[] buffer, GameObject source)
        {
            int count = Physics2D.OverlapCircle(origin, radius, AllOverlapFilter, buffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = buffer[i];
                if (col == null || col.gameObject == source) continue;
                if (enemyLayer >= 0 && col.gameObject.layer != enemyLayer) continue;
                if (col.TryGetComponent(out AxeLumberjack a)) a.ReceiveGroupAlert();
                else if (col.TryGetComponent(out TorchLogger t)) t.ReceiveGroupAlert();
                else if (col.TryGetComponent(out ChainsawLogger c)) c.ReceiveGroupAlert();
                else if (col.TryGetComponent(out NetTrapper n)) n.ReceiveGroupAlert();
            }
        }

        public static float ComputeSeparationX(Component self, int enemyLayer, Collider2D[] buffer, float minSpacing = 1.25f)
        {
            Vector2 myPos = self.transform.position;
            float push = 0f;
            int count = Physics2D.OverlapCircle(myPos + Vector2.up * 0.9f, minSpacing, AllOverlapFilter, buffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = buffer[i];
                if (col == null || col.gameObject == self.gameObject) continue;
                if (enemyLayer >= 0 && col.gameObject.layer != enemyLayer) continue;
                if (!IsLivingEnemyActor(col)) continue;
                Vector2 otherPos = col.transform.position;
                if (Mathf.Abs(otherPos.y - myPos.y) >= 1.5f) continue;
                float dx = myPos.x - otherPos.x;
                if (Mathf.Abs(dx) < minSpacing)
                {
                    float sign = Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : (self.GetHashCode() > col.GetHashCode() ? 1f : -1f);
                    push += sign * (minSpacing - Mathf.Abs(dx)) * 3.0f;
                }
            }
            return Mathf.Clamp(push, -2.8f, 2.8f);
        }

        public static bool TryClaimAttackSlot(Component owner)
        {
            float now = Time.time;
            int freeIdx = -1;
            for (int i = 0; i < AttackSlots.Length; i++)
            {
                if (AttackSlots[i] == null || !AttackSlots[i].gameObject.activeInHierarchy || AttackSlotExpiry[i] <= now)
                {
                    AttackSlots[i] = null;
                    AttackSlotExpiry[i] = 0f;
                }
                if (AttackSlots[i] == owner)
                {
                    AttackSlotExpiry[i] = now + 1.6f;
                    return true;
                }
                if (AttackSlots[i] == null && freeIdx < 0)
                {
                    freeIdx = i;
                }
            }
            if (freeIdx >= 0)
            {
                AttackSlots[freeIdx] = owner;
                AttackSlotExpiry[freeIdx] = now + 1.6f;
                return true;
            }
            return false;
        }

        public static void ReleaseAttackSlot(Component owner)
        {
            for (int i = 0; i < AttackSlots.Length; i++)
            {
                if (AttackSlots[i] == owner)
                {
                    AttackSlots[i] = null;
                    AttackSlotExpiry[i] = 0f;
                }
            }
        }

        public static void SpawnAlertMarker(Vector3 headPos)
        {
            if (_alertSprite == null)
            {
                const int w = 6;
                const int h = 14;
                _alertTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                Color clear = Color.clear;
                Color dark = new Color(0.12f, 0.06f, 0.05f, 1f);
                Color fill = new Color(1f, 0.30f, 0.16f, 1f);
                Color gold = new Color(1f, 0.85f, 0.35f, 1f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        _alertTex.SetPixel(x, y, clear);

                for (int y = 5; y <= 13; y++)
                {
                    _alertTex.SetPixel(1, y, dark);
                    _alertTex.SetPixel(4, y, dark);
                    Color inner = y >= 11 ? gold : fill;
                    _alertTex.SetPixel(2, y, (y == 13) ? dark : inner);
                    _alertTex.SetPixel(3, y, (y == 13) ? dark : inner);
                }
                _alertTex.SetPixel(2, 4, dark);
                _alertTex.SetPixel(3, 4, dark);

                for (int y = 0; y <= 3; y++)
                {
                    _alertTex.SetPixel(1, y, dark);
                    _alertTex.SetPixel(4, y, dark);
                    _alertTex.SetPixel(2, y, (y == 0 || y == 3) ? dark : gold);
                    _alertTex.SetPixel(3, y, (y == 0 || y == 3) ? dark : gold);
                }
                _alertTex.Apply();
                _alertSprite = Sprite.Create(_alertTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            }

            var go = new GameObject("AlertPopVfx");
            go.transform.position = headPos;
            var pop = go.AddComponent<AlertPopVfx>();
            pop.Init(_alertSprite);
            GameJuice.Burst(headPos, new Color(1f, 0.72f, 0.25f, 1f), 4, 3.0f, 0.14f);
        }
    }

    internal class AlertPopVfx : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _elapsed;
        private const float Duration = 0.55f;

        public void Init(Sprite sprite)
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.sortingOrder = 18;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            transform.position += Vector3.up * (1.2f * Time.deltaTime);
            float scale = t < 0.2f ? Mathf.Lerp(0.4f, 1.35f, t / 0.2f) : Mathf.Lerp(1.35f, 1.0f, (t - 0.2f) / 0.8f);
            transform.localScale = new Vector3(scale, scale, 1f);
            if (_sr != null) _sr.color = new Color(1f, 1f, 1f, 1f - t * t);
            if (_elapsed >= Duration) Destroy(gameObject);
        }
    }
}
