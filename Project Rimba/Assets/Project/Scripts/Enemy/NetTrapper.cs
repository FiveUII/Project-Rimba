using System.Collections;
using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    /// <summary>
    /// Indonesian wildlife poacher who casts woven capture nets to snare the Orangutan.
    /// Light target (pullable with Python RMB).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class NetTrapper : MonoBehaviour, IDamageable, IKnockbackable, IPythonTarget
    {
        private enum State { Patrol, Windup, Cooldown, Defeated }

        [Header("References")]
        [SerializeField] private Transform playerTorso;
        [SerializeField] private GameObject netProjectilePrefab;

        [Header("Stats")]
        [SerializeField] private float maxHp = 55f;
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float patrolRange = 3.2f;
        [SerializeField] private float patrolPauseDuration = 0.7f;
        [SerializeField] private float detectRange = 13.5f;
        [SerializeField] private float windupDuration = 0.72f;
        [SerializeField] private float attackCooldown = 2.6f;
        [SerializeField] private Vector2 throwSpawnOffset = new Vector2(0.65f, 1.55f);
        [SerializeField] private Color arcColor = new Color(0.86f, 0.74f, 0.45f, 0.85f);

        public bool IsDefeated => _state == State.Defeated;
        public event System.Action OnDefeated;

        public bool IsHeavyTarget => false;
        public bool CanBePythonTargeted => _state != State.Defeated;
        public Vector2 GetPythonAnchorWorld() => (Vector2)transform.position + Vector2.up * 1.25f;

        public void OnPythonPulled(Vector2 pullTargetWorld, float stunDuration)
        {
            if (_state == State.Defeated) return;
            EnemyCombatHelper.ReleaseAttackSlot(this);
            if (_arcLine != null) _arcLine.enabled = false;
            _pullTarget = pullTargetWorld;
            _pullTimer = 0.22f;
            if (pullTargetWorld.y < transform.position.y - 0.35f)
            {
                _dropThroughUntil = Time.time + 0.55f;
                _fallVelY = Mathf.Min(_fallVelY, -4.0f);
            }
            _state = State.Cooldown;
            _stateTimer = Mathf.Max(_stateTimer, stunDuration);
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
            if (_state == State.Defeated) return;
            _groupAlertUntil = Time.time + 6.0f;
            if (Time.time > _lastAlertPopTime + 3.5f)
            {
                _lastAlertPopTime = Time.time;
                EnemyCombatHelper.SpawnAlertMarker(transform.position + Vector3.up * 2.6f);
            }
        }

        private const int ArcSegments = 10;
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsWindingUp = Animator.StringToHash("IsWindingUp");
        private static readonly int AnimIsDefeated = Animator.StringToHash("IsDefeated");
        private static readonly int AnimThrow = Animator.StringToHash("Throw");
        private static readonly int AnimHurt = Animator.StringToHash("Hurt");
        private static readonly int AnimDefeat = Animator.StringToHash("Defeat");

        private State _state = State.Patrol;
        private Vector2 _startPos;
        private Vector2 _initialSpawnPos;
        private float _currentHp;
        private float _stateTimer;
        private float _patrolPauseTimer;
        private float _currentMoveSpeed;
        private int _facingDir = -1;
        private SpriteRenderer _sprite;
        private Animator _animator;
        private Color _baseColor = Color.white;
        private LineRenderer _arcLine;
        private Vector2 _aimedVelocity;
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
            attackCooldown *= GameDifficulty.EnemyCooldownMultiplier;
            _currentHp = maxHp;
            _startPos = transform.position;
            _initialSpawnPos = transform.position;
            if (playerTorso == null)
            {
                var playerCtrl = Object.FindAnyObjectByType<OrangutanController>();
                if (playerCtrl != null) playerTorso = playerCtrl.transform;
            }
            _sprite = GetComponentInChildren<SpriteRenderer>();
            _animator = GetComponentInChildren<Animator>();
            if (_sprite != null) _baseColor = _sprite.color;

            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = _groundLayer >= 0,
                layerMask = _groundLayer >= 0 ? (1 << _groundLayer) : 0,
                useTriggers = false
            };

            var lineObj = new GameObject("NetArc_Line");
            lineObj.transform.SetParent(transform, false);
            _arcLine = lineObj.AddComponent<LineRenderer>();
            _arcLine.useWorldSpace = true;
            _arcLine.positionCount = ArcSegments;
            _arcLine.startWidth = 0.08f;
            _arcLine.endWidth = 0.03f;
            _arcLine.sortingOrder = 11;
            _arcLine.material = new Material(Shader.Find("Sprites/Default"));
            _arcLine.enabled = false;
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
            _koSlideVelX = 0f;
            _fallVelY = 0f;
            _dominoTimer = 0f;
            _dominoHitIdCount = 0;
            _pullTimer = 0f;
            _dropThroughUntil = 0f;
            _flinchTimer = 0f;
            _groupAlertUntil = 0f;
            _patrolPauseTimer = 0f;
            if (_arcLine != null) _arcLine.enabled = false;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
            if (_sprite != null)
            {
                _sprite.color = _baseColor;
                _sprite.transform.localRotation = Quaternion.identity;
                _sprite.transform.localPosition = Vector3.zero;
            }
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetBool(AnimIsDefeated, false);
                _animator.SetBool(AnimIsWindingUp, false);
                _animator.Rebind();
                _animator.Update(0f);
            }
        }

        private void OnDisable()
        {
            EnemyCombatHelper.ReleaseAttackSlot(this);
            if (_arcLine != null) _arcLine.enabled = false;
        }

        private void Update()
        {
            _currentMoveSpeed = 0f;
            bool pulling = _pullTimer > 0f && _state != State.Defeated;
            if (pulling)
            {
                EnemyCombatHelper.StepPythonPull(this, _groundFilter, _losHits, _pullTarget, ref _pullTimer);
            }
            if (_dominoTimer > 0f && Mathf.Abs(_koSlideVelX) > 0.1f)
            {
                EnemyCombatHelper.StepDominoSlide(
                    this,
                    _enemyLayer,
                    _groundFilter,
                    _losHits,
                    _dominoHits,
                    _dominoHitObjs,
                    ref _dominoHitIdCount,
                    ref _koSlideVelX,
                    ref _dominoTimer,
                    _state != State.Defeated,
                    65f,
                    15f,
                    (dmg, norm) => TakeDamage(dmg, norm));
            }

            bool airborne;
            if (pulling)
            {
                airborne = true;
            }
            else
            {
                bool ignoreOneWay = _state != State.Defeated && Time.time < _dropThroughUntil && transform.position.y > _pullTarget.y + 0.25f;
                airborne = EnemyCombatHelper.StepVerticalGravity(
                    this,
                    _groundFilter,
                    _losHits,
                    _dominoHits,
                    ref _fallVelY,
                    _state != State.Defeated,
                    Mathf.Min(_startPos.y - 8.5f, -5.5f),
                    (dmg, norm) => TakeDamage(dmg, norm),
                    out bool justLanded,
                    ignoreOneWay);
                if (justLanded && _state != State.Defeated)
                {
                    _startPos = transform.position;
                }
            }

            if (airborne && _state != State.Defeated)
            {
                UpdateAnimator();
                return;
            }
            if (_flinchTimer > 0f && _state != State.Defeated)
            {
                _flinchTimer -= Time.deltaTime;
                UpdateAnimator();
                return;
            }

            switch (_state)
            {
                case State.Patrol:
                    UpdatePatrol();
                    break;
                case State.Windup:
                    _stateTimer -= Time.deltaTime;
                    UpdateArcPreview();
                    if (_stateTimer <= 0f) ThrowNet();
                    break;
                case State.Cooldown:
                    _stateTimer -= Time.deltaTime;
                    TryKitePlayer();
                    if (_stateTimer <= 0f) _state = State.Patrol;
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
                        _koSlideVelX = Mathf.MoveTowards(_koSlideVelX, 0f, 14f * Time.deltaTime);
                    }
                    break;
            }
            UpdateAnimator();
        }

        private void UpdateAnimator()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            _animator.SetFloat(AnimSpeed, _currentMoveSpeed);
            _animator.SetBool(AnimIsWindingUp, _state == State.Windup);
            _animator.SetBool(AnimIsDefeated, _state == State.Defeated);
        }

        private bool TryKitePlayer()
        {
            if (playerTorso == null) return false;
            float dx = playerTorso.position.x - transform.position.x;
            float dy = Mathf.Abs(playerTorso.position.y - transform.position.y);
            if (Mathf.Abs(dx) >= 4.0f || dy > 2.4f) return false;

            int retreatDir = dx >= 0f ? -1 : 1;
            _facingDir = -retreatDir;
            Vector2 chest = (Vector2)transform.position + Vector2.up * 0.9f;
            if (!HasSolidObstacle(chest, chest + new Vector2(retreatDir * 0.75f, 0f))
                && EnemyCombatHelper.HasSolidGroundAhead(transform.position, retreatDir, _groundLayer, _groundFilter, _losHits))
            {
                transform.Translate(retreatDir * 3.4f * Time.deltaTime, 0f, 0f);
                _currentMoveSpeed = 3.4f;
            }
            ApplyFacing();
            return true;
        }

        private void UpdatePatrol()
        {
            bool kiting = TryKitePlayer();
            if (!kiting && Time.time < _groupAlertUntil && playerTorso != null)
            {
                float adx = playerTorso.position.x - transform.position.x;
                float ady = Mathf.Abs(playerTorso.position.y - transform.position.y);
                float adist = Mathf.Abs(adx);
                if (adist > detectRange && adist <= 20f && ady <= 3.0f)
                {
                    int chaseDir = adx >= 0f ? 1 : -1;
                    _facingDir = chaseDir;
                    Vector2 chest = (Vector2)transform.position + Vector2.up * 0.9f;
                    if (!HasSolidObstacle(chest, chest + new Vector2(chaseDir * 0.75f, 0f))
                        && EnemyCombatHelper.HasSolidGroundAhead(transform.position, chaseDir, _groundLayer, _groundFilter, _losHits))
                    {
                        transform.Translate(chaseDir * 3.0f * Time.deltaTime, 0f, 0f);
                        _currentMoveSpeed = 3.0f;
                    }
                    ApplyFacing();
                    return;
                }
            }

            if (!kiting && patrolRange > 0.05f)
            {
                if (_patrolPauseTimer > 0f)
                {
                    _patrolPauseTimer -= Time.deltaTime;
                }
                else
                {
                    float minX = _startPos.x - patrolRange;
                    float maxX = _startPos.x + patrolRange;
                    float nextX = transform.position.x + _facingDir * moveSpeed * Time.deltaTime;
                    Vector2 chest = (Vector2)transform.position + Vector2.up * 0.9f;
                    if (HasSolidObstacle(chest, chest + new Vector2(_facingDir * 0.7f, 0f))
                        || !EnemyCombatHelper.HasSolidGroundAhead(transform.position, _facingDir, _groundLayer, _groundFilter, _losHits))
                    {
                        _facingDir = -_facingDir;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else if (_facingDir > 0 && nextX >= maxX)
                    {
                        if (transform.position.x < maxX)
                            transform.position = new Vector3(maxX, transform.position.y, transform.position.z);
                        _facingDir = -1;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else if (_facingDir < 0 && nextX <= minX)
                    {
                        if (transform.position.x > minX)
                            transform.position = new Vector3(minX, transform.position.y, transform.position.z);
                        _facingDir = 1;
                        _patrolPauseTimer = patrolPauseDuration;
                    }
                    else
                    {
                        transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                        _currentMoveSpeed = moveSpeed;
                    }
                }
            }

            ApplyFacing();

            if (playerTorso == null || netProjectilePrefab == null) return;
            float dist = Vector2.Distance(transform.position, playerTorso.position);
            if (dist <= detectRange)
            {
                Vector2 origin = GetThrowOrigin();
                Vector2 target = (Vector2)playerTorso.position + Vector2.up * 0.4f;
                if (!HasSolidObstacle(origin, target) && EnemyCombatHelper.TryClaimAttackSlot(this))
                {
                    _facingDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                    ApplyFacing();
                    _state = State.Windup;
                    _stateTimer = windupDuration;
                    _aimedVelocity = ComputeArcVelocity(origin, target);
                    EnemyCombatHelper.BroadcastAlert(transform.position, 10.5f, _enemyLayer, _dominoHits, gameObject);
                    GameJuice.Burst(origin, new Color(0.85f, 0.72f, 0.48f, 1f), 5, 2.5f, 0.14f);
                }
            }
        }

        private void UpdateArcPreview()
        {
            if (_arcLine == null) return;
            if (playerTorso != null && _stateTimer > 0.22f)
            {
                _facingDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                ApplyFacing();
                _aimedVelocity = ComputeArcVelocity(GetThrowOrigin(), (Vector2)playerTorso.position + Vector2.up * 0.4f);
            }

            Vector2 origin = GetThrowOrigin();
            float gravity = Physics2D.gravity.y * 0.85f;
            float previewTime = 0.68f;
            _arcLine.enabled = true;
            Color c = _stateTimer <= 0.22f
                ? Color.Lerp(arcColor, Color.white, 0.45f + 0.35f * Mathf.Sin(Time.time * 28f))
                : arcColor;
            _arcLine.startColor = c;
            _arcLine.endColor = new Color(c.r, c.g, c.b, 0.15f);

            for (int i = 0; i < ArcSegments; i++)
            {
                float t = (i / (float)(ArcSegments - 1)) * previewTime;
                Vector2 pt = origin + _aimedVelocity * t + new Vector2(0f, 0.5f * gravity * t * t);
                _arcLine.SetPosition(i, new Vector3(pt.x, pt.y, 0f));
            }
        }

        private void ThrowNet()
        {
            EnemyCombatHelper.ReleaseAttackSlot(this);
            if (_arcLine != null) _arcLine.enabled = false;
            Vector2 origin = GetThrowOrigin();
            var projGo = Instantiate(netProjectilePrefab, origin, Quaternion.identity);
            if (projGo.TryGetComponent(out NetProjectile net))
            {
                net.Initialize(_aimedVelocity);
            }
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.SetTrigger(AnimThrow);
            GameJuice.Play(SfxId.EnAxeThrow, 0.72f, 0.04f);
            _state = State.Cooldown;
            _stateTimer = attackCooldown;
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

            if (_state == State.Windup && _arcLine != null) _arcLine.enabled = false;
            _state = State.Cooldown;
            _stateTimer = Mathf.Max(_stateTimer, 0.75f);
            _koSlideVelX = velocity.x;
            _dominoTimer = Mathf.Max(_dominoTimer, dominoDuration);
            _dominoHitIdCount = 0;
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_state == State.Defeated) return;
            _currentHp -= amount;

            if (_currentHp <= 0f)
            {
                EnemyCombatHelper.ReleaseAttackSlot(this);
                _state = State.Defeated;
                _pullTimer = 0f;
                _dropThroughUntil = 0f;
                if (_arcLine != null) _arcLine.enabled = false;
                var col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                if (_hitFlashRoutine != null) { StopCoroutine(_hitFlashRoutine); _hitFlashRoutine = null; }
                bool hasAnim = _animator != null && _animator.runtimeAnimatorController != null;
                if (hasAnim)
                {
                    _animator.SetBool(AnimIsDefeated, true);
                    _animator.SetTrigger(AnimDefeat);
                }
                if (_sprite != null)
                {
                    _sprite.color = hasAnim ? new Color(0.85f, 0.80f, 0.80f, 1f) : new Color(0.45f, 0.35f, 0.30f, 0.75f);
                }
                float knockSpeed = (Mathf.Abs(hitNormal.x) > 0.1f ? Mathf.Sign(hitNormal.x) : -_facingDir) * 3.5f;
                if (_dominoTimer <= 0f || Mathf.Abs(knockSpeed) > Mathf.Abs(_koSlideVelX))
                {
                    _koSlideVelX = knockSpeed;
                }
                GameJuice.Play(SfxId.EnKo, 0.85f, 0.02f);
                GameJuice.Burst(transform.position + Vector3.up * 1.2f, new Color(0.85f, 0.72f, 0.48f, 1f), 14, 6.2f, 0.18f);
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
                _stateTimer = 0.6f;
                if (_arcLine != null) _arcLine.enabled = false;
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetTrigger(AnimHurt);
            }
            if (_sprite != null)
            {
                if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
                _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
            }
            GameJuice.Burst(transform.position + Vector3.up * 1.2f, new Color(0.9f, 0.8f, 0.5f, 1f), 6, 4.2f, 0.14f);
        }

        private IEnumerator HitFlashRoutine()
        {
            if (_sprite != null) _sprite.color = new Color(1f, 0.5f, 0.4f, 1f);
            yield return new WaitForSeconds(0.09f);
            if (_sprite != null && _state != State.Defeated) _sprite.color = _baseColor;
            _hitFlashRoutine = null;
        }

        private void ApplyFacing()
        {
            // net_trapper faces LEFT by default; flipX = true faces RIGHT.
            if (_sprite != null) _sprite.flipX = _facingDir > 0;
        }

        private Vector2 GetThrowOrigin()
        {
            return (Vector2)transform.position + new Vector2(_facingDir * throwSpawnOffset.x, throwSpawnOffset.y);
        }

        private static Vector2 ComputeArcVelocity(Vector2 origin, Vector2 target)
        {
            Vector2 delta = target - origin;
            float dist = delta.magnitude;
            float t = Mathf.Clamp(dist / 11.5f, 0.42f, 1.05f);
            float gravity = Physics2D.gravity.y * 0.85f;
            float vx = delta.x / t;
            float vy = (delta.y - 0.5f * gravity * t * t) / t;
            return new Vector2(vx, vy);
        }

        private bool HasSolidObstacle(Vector2 from, Vector2 to)
        {
            if (_groundLayer < 0) return false;
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.05f) return false;

            int count = Physics2D.Raycast(from, delta / dist, _groundFilter, _losHits, dist);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _losHits[i].collider;
                if (col != null && !col.usedByEffector && col.GetComponent<PlatformEffector2D>() == null) return true;
            }
            return false;
        }
    }
}
