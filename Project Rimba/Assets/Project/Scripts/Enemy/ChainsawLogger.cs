using System.Collections;
using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    /// <summary>
    /// Elite logger with telegraphed RevUp -> high-speed Rush -> vulnerable Stall cycle.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ChainsawLogger : MonoBehaviour, IDamageable, IKnockbackable, IPythonTarget
    {
        private enum State { Patrol, RevUp, Rush, Stall, Defeated }

        [Header("Stats")]
        [SerializeField] private float maxHp = 110f;
        [SerializeField] private float patrolSpeed = 1.8f;
        [SerializeField] private float rushSpeed = 11.5f;
        [SerializeField] private float patrolRange = 3.0f;
        [SerializeField] private float patrolPauseDuration = 0.4f;

        [Header("Chainsaw AI")]
        [SerializeField] private Transform playerTorso;
        [SerializeField] private float detectRange = 10.5f;
        [SerializeField] private float revUpDuration = 0.90f;
        [SerializeField] private float rushDuration = 0.90f;
        [SerializeField] private float rushDamage = 2f;
        [SerializeField] private float stallDuration = 1.50f;
        [SerializeField] private float stallDamageMultiplier = 1.25f;

        public bool IsDefeated => _state == State.Defeated;
        public event System.Action OnDefeated;

        public bool IsHeavyTarget => true;
        public bool CanBePythonTargeted => _state != State.Defeated;
        public Vector2 GetPythonAnchorWorld() => (Vector2)transform.position + Vector2.up * 1.35f;
        public void OnPythonPulled(Vector2 pullTargetWorld, float stunDuration) { }

        public void OnPythonZipped()
        {
            if (_state == State.Defeated) return;
            GameJuice.Burst(GetPythonAnchorWorld(), new Color(1f, 0.82f, 0.35f, 1f), 8, 4.5f, 0.14f);
            if (playerTorso != null)
            {
                _facingDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                ApplyFacing();
            }
        }

        public void ReceiveGroupAlert()
        {
            if (_state == State.Defeated) return;
            _groupAlertUntil = Time.time + 6.0f;
            if (Time.time > _lastAlertPopTime + 3.5f)
            {
                _lastAlertPopTime = Time.time;
                EnemyCombatHelper.SpawnAlertMarker(transform.position + Vector3.up * 2.8f);
            }
        }

        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsRevving = Animator.StringToHash("IsRevving");
        private static readonly int AnimIsRushing = Animator.StringToHash("IsRushing");
        private static readonly int AnimIsStalled = Animator.StringToHash("IsStalled");
        private static readonly int AnimIsDefeated = Animator.StringToHash("IsDefeated");
        private static readonly int AnimHurt = Animator.StringToHash("Hurt");
        private static readonly int AnimDefeat = Animator.StringToHash("Defeat");

        private State _state = State.Patrol;
        private Vector2 _startPos;
        private Vector2 _initialSpawnPos;
        private float _currentHp;
        private float _stateTimer;
        private float _patrolPauseTimer;
        private float _sparkTimer;
        private float _currentMoveSpeed;
        private int _facingDir = -1;
        private SpriteRenderer _sprite;
        private Animator _animator;
        private Vector3 _visualOrigin;
        private Color _baseColor = Color.white;
        private float _koSlideVelX;
        private float _fallVelY;
        private float _dominoTimer;
        private float _groupAlertUntil;
        private float _lastAlertPopTime;
        private Coroutine _hitFlashRoutine;
        private int _groundLayer;
        private int _enemyLayer;
        private int _playerLayer;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[4];
        private readonly Collider2D[] _dominoHits = new Collider2D[8];
        private readonly GameObject[] _dominoHitObjs = new GameObject[4];
        private int _dominoHitIdCount;

        private static readonly Color RevColor = new Color(1f, 0.72f, 0.40f, 1f);
        private static readonly Color StallColor = new Color(0.75f, 0.78f, 0.82f, 1f);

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
            _groupAlertUntil = 0f;
            _patrolPauseTimer = 0f;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
            if (_sprite != null)
            {
                _sprite.color = _baseColor;
                _sprite.transform.localRotation = Quaternion.identity;
                _sprite.transform.localPosition = _visualOrigin;
            }
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetBool(AnimIsDefeated, false);
                _animator.SetBool(AnimIsRevving, false);
                _animator.SetBool(AnimIsRushing, false);
                _animator.SetBool(AnimIsStalled, false);
                _animator.Rebind();
                _animator.Update(0f);
            }
        }

        private void OnDisable()
        {
            EnemyCombatHelper.ReleaseAttackSlot(this);
        }

        private void Awake()
        {
            maxHp = Mathf.Round(maxHp * GameDifficulty.EnemyHpMultiplier);
            patrolSpeed *= GameDifficulty.EnemySpeedMultiplier;
            rushSpeed *= GameDifficulty.EnemySpeedMultiplier;
            rushDamage = GameDifficulty.ChainsawRushDamage;
            _currentHp = maxHp;
            _startPos = transform.position;
            _initialSpawnPos = transform.position;
            _sprite = GetComponentInChildren<SpriteRenderer>();
            _animator = GetComponentInChildren<Animator>();
            if (_sprite != null)
            {
                _baseColor = _sprite.color;
                _visualOrigin = _sprite.transform.localPosition;
            }

            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
            _playerLayer = LayerMask.NameToLayer("PlayerBody");
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = _groundLayer >= 0,
                layerMask = _groundLayer >= 0 ? (1 << _groundLayer) : 0,
                useTriggers = false
            };
        }

        private void Update()
        {
            _currentMoveSpeed = 0f;
            if (_dominoTimer > 0f && Mathf.Abs(_koSlideVelX) > 0.1f)
            {
                EnemyCombatHelper.StepDominoSlide(
                    this,
                    _enemyLayer,
                    _groundFilter,
                    _hits,
                    _dominoHits,
                    _dominoHitObjs,
                    ref _dominoHitIdCount,
                    ref _koSlideVelX,
                    ref _dominoTimer,
                    _state != State.Defeated,
                    45f,
                    15f,
                    (dmg, norm) => TakeDamage(dmg, norm));
            }

            bool airborne = EnemyCombatHelper.StepVerticalGravity(
                this,
                _groundFilter,
                _hits,
                _dominoHits,
                ref _fallVelY,
                _state != State.Defeated,
                Mathf.Min(_startPos.y - 8.5f, -5.5f),
                (dmg, norm) => TakeDamage(dmg, norm),
                out bool justLanded);
            if (justLanded && _state != State.Defeated)
            {
                _startPos = transform.position;
            }
            if (airborne && _state != State.Defeated)
            {
                UpdateAnimator();
                return;
            }

            switch (_state)
            {
                case State.Patrol:
                    UpdatePatrol();
                    break;
                case State.RevUp:
                    UpdateRevUp();
                    break;
                case State.Rush:
                    UpdateRush();
                    break;
                case State.Stall:
                    UpdateStall();
                    break;
                case State.Defeated:
                    if (Mathf.Abs(_koSlideVelX) > 0.01f)
                    {
                        float dx = _koSlideVelX * Time.deltaTime;
                        if (!EnemyCombatHelper.HasSolidWallAhead(transform.position, _koSlideVelX >= 0f ? 1 : -1, Mathf.Abs(dx) + 0.60f, _groundFilter, _hits))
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
            if (_animator == null) return;
            _animator.SetFloat(AnimSpeed, _currentMoveSpeed);
            _animator.SetBool(AnimIsRevving, _state == State.RevUp);
            _animator.SetBool(AnimIsRushing, _state == State.Rush);
            _animator.SetBool(AnimIsStalled, _state == State.Stall);
            _animator.SetBool(AnimIsDefeated, _state == State.Defeated);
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
                    float nextX = transform.position.x + _facingDir * patrolSpeed * Time.deltaTime;
                    if (!CanMoveHorizontal(_facingDir, 0.75f))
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
                        _currentMoveSpeed = patrolSpeed;
                    }
                }
            }
            ApplyFacing();

            if (playerTorso == null) return;
            float dx = playerTorso.position.x - transform.position.x;
            float dy = Mathf.Abs(playerTorso.position.y - transform.position.y);
            if (Mathf.Abs(dx) <= detectRange && dy <= 3.0f && !HasWallBetween((Vector2)transform.position + Vector2.up * 1.1f, (Vector2)playerTorso.position + Vector2.up * 0.8f))
            {
                if (EnemyCombatHelper.TryClaimAttackSlot(this))
                {
                    _facingDir = dx >= 0f ? 1 : -1;
                    ApplyFacing();
                    _state = State.RevUp;
                    _stateTimer = revUpDuration;
                    _sparkTimer = 0f;
                    EnemyCombatHelper.BroadcastAlert(transform.position, 10.5f, _enemyLayer, _dominoHits, gameObject);
                    GameJuice.Play(SfxId.EnSawRev, 0.86f, 0.02f);
                }
                return;
            }

            float pursueRange = Time.time < _groupAlertUntil ? 22f : 17.5f;
            if (Mathf.Abs(dx) <= pursueRange && dy <= 3.5f)
            {
                int chaseDir = dx >= 0f ? 1 : -1;
                float sepX = EnemyCombatHelper.ComputeSeparationX(this, _enemyLayer, _dominoHits);
                float desiredVx = chaseDir * 3.8f + sepX;
                int moveDir = desiredVx >= 0f ? 1 : -1;
                _facingDir = chaseDir;
                if (Mathf.Abs(desiredVx) > 0.1f && CanMoveHorizontal(moveDir, 0.75f))
                {
                    transform.Translate(desiredVx * Time.deltaTime, 0f, 0f);
                    _currentMoveSpeed = Mathf.Abs(desiredVx);
                }
                ApplyFacing();
            }
        }

        private void UpdateRevUp()
        {
            _stateTimer -= Time.deltaTime;
            if (_sprite != null)
            {
                float shake = Mathf.Sin(Time.time * 72f) * 0.06f;
                _sprite.transform.localPosition = _visualOrigin + new Vector3(shake, 0f, 0f);
                if (_hitFlashRoutine == null) _sprite.color = RevColor;
            }

            _sparkTimer -= Time.deltaTime;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.14f;
                Vector3 tip = transform.position + new Vector3(_facingDir * 1.15f, 1.35f, 0f);
                GameJuice.Burst(tip, new Color(1f, 0.82f, 0.35f, 1f), 5, 4.2f, 0.14f);
            }

            if (_stateTimer <= 0f)
            {
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                _state = State.Rush;
                _stateTimer = rushDuration;
                GameJuice.Play(SfxId.EnSawRush, 0.86f, 0.02f);
            }
        }

        private void UpdateRush()
        {
            _stateTimer -= Time.deltaTime;
            float step = _facingDir * rushSpeed * Time.deltaTime;

            if (!CanMoveHorizontal(_facingDir, Mathf.Abs(step) + 0.85f))
            {
                EnterStall(hitWall: true);
                return;
            }

            transform.Translate(step, 0f, 0f);

            _sparkTimer -= Time.deltaTime;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.09f;
                GameJuice.Burst(transform.position + new Vector3(-_facingDir * 0.5f, 0.25f, 0f), new Color(0.85f, 0.55f, 0.25f, 1f), 3, 3.0f, 0.13f);
            }

            if (_playerLayer >= 0)
            {
                Vector2 boxCenter = (Vector2)transform.position + new Vector2(_facingDir * 0.45f, 1.3f);
                Collider2D hit = Physics2D.OverlapBox(boxCenter, new Vector2(1.5f, 2.2f), 0f, 1 << _playerLayer);
                if (hit != null && hit.TryGetComponent(out IDamageable target))
                {
                    target.TakeDamage(rushDamage, new Vector2(_facingDir, 0.3f).normalized);
                }
            }

            if (_stateTimer <= 0f)
            {
                EnterStall(hitWall: false);
            }
        }

        private void EnterStall(bool hitWall)
        {
            EnemyCombatHelper.ReleaseAttackSlot(this);
            _state = State.Stall;
            _stateTimer = stallDuration;
            _sparkTimer = 0f;
            if (hitWall)
            {
                GameJuice.Play(SfxId.EnSawStall, 0.86f, 0.02f);
                if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D cam))
                {
                    cam.Shake(0.18f, 0.12f);
                }
            }
        }

        private void UpdateStall()
        {
            _stateTimer -= Time.deltaTime;
            if (_sprite != null && _hitFlashRoutine == null)
            {
                _sprite.color = StallColor;
            }

            _sparkTimer -= Time.deltaTime;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = 0.28f;
                Vector3 engine = transform.position + new Vector3(_facingDir * 0.85f, 1.35f, 0f);
                GameJuice.Burst(engine, StallColor, 3, 2.2f, 0.14f);
            }

            if (_stateTimer <= 0f)
            {
                if (_sprite != null && _hitFlashRoutine == null) _sprite.color = _baseColor;
                _startPos = transform.position;
                _patrolPauseTimer = patrolPauseDuration;
                if (playerTorso != null)
                {
                    _facingDir = playerTorso.position.x >= transform.position.x ? 1 : -1;
                    ApplyFacing();
                }
                _state = State.Patrol;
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

            if (_state == State.Rush)
            {
                if (!interruptHeavy) return;
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                EnterStall(hitWall: false);
            }
            else if (_state == State.RevUp && interruptHeavy)
            {
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                EnterStall(hitWall: false);
            }

            _koSlideVelX = velocity.x * 0.65f;
            _dominoTimer = Mathf.Max(_dominoTimer, dominoDuration);
            _dominoHitIdCount = 0;
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_state == State.Defeated) return;
            float dmg = _state == State.Stall ? amount * stallDamageMultiplier : amount;
            _currentHp -= dmg;

            if (_currentHp <= 0f)
            {
                EnemyCombatHelper.ReleaseAttackSlot(this);
                _state = State.Defeated;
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
                    _sprite.transform.localPosition = _visualOrigin;
                    _sprite.color = hasAnim ? new Color(0.85f, 0.80f, 0.80f, 1f) : new Color(0.45f, 0.38f, 0.38f, 0.75f);
                    if (!hasAnim)
                    {
                        _sprite.transform.localRotation = Quaternion.Euler(0f, 0f, _facingDir > 0 ? 90f : -90f);
                        _sprite.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                    }
                }
                float knockSpeed = (Mathf.Abs(hitNormal.x) > 0.1f ? Mathf.Sign(hitNormal.x) : -_facingDir) * 3.8f;
                if (_dominoTimer <= 0f || Mathf.Abs(knockSpeed) > Mathf.Abs(_koSlideVelX))
                {
                    _koSlideVelX = knockSpeed;
                }
                GameJuice.Play(SfxId.EnKo, 0.88f, 0.02f);
                GameJuice.Burst(transform.position + Vector3.up * 1.4f, new Color(1f, 0.68f, 0.25f, 1f), 18, 7f, 0.18f);
                StyleTracker.RecordEnemyDefeated();
                OnDefeated?.Invoke();
                return;
            }

            EnemyCombatHelper.BroadcastAlert(transform.position, 10.5f, _enemyLayer, _dominoHits, gameObject);
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetTrigger(AnimHurt);
            }
            if (_sprite != null)
            {
                if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
                _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
            }
            GameJuice.Burst(transform.position + Vector3.up * 1.3f, new Color(1f, 0.9f, 0.5f, 1f), 8, 4.5f, 0.14f);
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
            // chainsaw_logger.png faces LEFT by default; flipX = true faces RIGHT.
            if (_sprite != null) _sprite.flipX = _facingDir > 0;
        }

        private bool CanMoveHorizontal(int dir, float probeDist)
        {
            Vector2 chest = (Vector2)transform.position + Vector2.up * 1.0f;
            if (HasWallBetween(chest, chest + new Vector2(dir * probeDist, 0f))) return false;
            if (_groundLayer < 0) return true;
            Vector2 footAhead = (Vector2)transform.position + new Vector2(dir * (probeDist + 0.35f), 0.35f);
            int groundHits = Physics2D.Raycast(footAhead, Vector2.down, _groundFilter, _hits, 1.3f);
            return groundHits > 0;
        }

        private bool HasWallBetween(Vector2 from, Vector2 to)
        {
            if (_groundLayer < 0) return false;
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.02f) return false;
            int count = Physics2D.Raycast(from, delta / dist, _groundFilter, _hits, dist);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hits[i].collider;
                if (col != null && !col.usedByEffector && col.GetComponent<PlatformEffector2D>() == null) return true;
            }
            return false;
        }
    }
}
