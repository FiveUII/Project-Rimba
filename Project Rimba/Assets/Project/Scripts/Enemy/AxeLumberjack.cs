using System.Collections;
using UnityEngine;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    [RequireComponent(typeof(Collider2D))]
    public class AxeLumberjack : MonoBehaviour, IDamageable, IKnockbackable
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
        private float _dominoTimer;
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

        private void OnDisable()
        {
            if (_trajectoryLine != null) _trajectoryLine.enabled = false;
        }

        private void Update()
        {
            if (_dominoTimer > 0f && Mathf.Abs(_koSlideVelX) > 0.1f)
            {
                UpdateDominoSlide();
                if (_state == State.Defeated) return;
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
                    StartWindupAgainstPlayer(targetDir, origin, dist);
                    return;
                }

                if (patrolRange > 0.05f
                    && Mathf.Abs(dx) <= chaseRange
                    && dy <= 2.8f
                    && Mathf.Abs(transform.position.x - _startPos.x) <= maxChaseDistanceFromSpawn
                    && !HasSolidObstacleBetween(origin, playerTorso.position, out _))
                {
                    _patrolDir = targetDir;
                    _patrolPauseTimer = 0f;
                    _state = State.Chase;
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
            if (Mathf.Abs(dx) > chaseRange * 1.35f || dy > 4.5f || Mathf.Abs(transform.position.x - _startPos.x) > maxChaseDistanceFromSpawn + 1.5f)
            {
                _patrolPauseTimer = patrolPauseDuration;
                _state = State.Patrol;
                return;
            }

            int targetDir = dx >= 0f ? 1 : -1;
            _patrolDir = targetDir;
            Vector2 origin = GetThrowOrigin(targetDir);
            bool clearLos = !HasSolidObstacleBetween(origin, playerTorso.position, out _);

            if (dist <= attackRange && clearLos)
            {
                StartWindupAgainstPlayer(targetDir, origin, dist);
                return;
            }

            if (axeProjectilePrefab != null && dist <= throwRange && dist > attackRange * 1.35f && clearLos)
            {
                StartWindupAgainstPlayer(targetDir, origin, dist);
                return;
            }

            Vector2 chest = (Vector2)transform.position + Vector2.up * 0.8f;
            bool canStep = Mathf.Abs(dx) > attackRange * 0.72f
                        && !HasSolidObstacleBetween(chest, chest + new Vector2(targetDir * 0.85f, 0f), out _)
                        && EnemyCombatHelper.HasSolidGroundAhead(transform.position, targetDir, _groundLayer, _groundFilter, _losHits)
                        && !EnemyCombatHelper.HasHazardAhead(chest, targetDir, _dominoHits);

            if (canStep)
            {
                _patrolPauseTimer = 0f;
                float nextX = Mathf.Clamp(
                    transform.position.x + targetDir * chaseSpeed * Time.deltaTime,
                    _startPos.x - maxChaseDistanceFromSpawn,
                    _startPos.x + maxChaseDistanceFromSpawn);
                transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
            }
            else
            {
                _patrolPauseTimer = 0.1f;
                if (axeProjectilePrefab != null && dist <= throwRange * 1.15f && clearLos)
                {
                    StartWindupAgainstPlayer(targetDir, origin, dist);
                }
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
            bool hitWall = false;
            if (groundFilter.useLayerMask)
            {
                int wCount = Physics2D.Raycast(chest, new Vector2(moveSign, 0f), groundFilter, rayHits, Mathf.Abs(dx) + 0.62f);
                for (int i = 0; i < wCount; i++)
                {
                    Collider2D wc = rayHits[i].collider;
                    if (wc != null && !wc.usedByEffector && wc.GetComponent<PlatformEffector2D>() == null)
                    {
                        hitWall = true;
                        break;
                    }
                }
            }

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
                    StyleTracker.RecordStyle("BAKAR BALIK!", 250, "hazard_kill");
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
                StyleTracker.RecordStyle("DOMINO!", 200, "domino");
            }

            return false;
        }

        private static bool IsLivingEnemyActor(Collider2D col)
        {
            if (col.TryGetComponent(out AxeLumberjack a)) return !a.IsDefeated;
            if (col.TryGetComponent(out TorchLogger t)) return !t.IsDefeated;
            if (col.TryGetComponent(out ChainsawLogger c)) return !c.IsDefeated;
            if (col.TryGetComponent(out ArsonistBoss b)) return !b.IsDefeated;
            return false;
        }
    }
}
