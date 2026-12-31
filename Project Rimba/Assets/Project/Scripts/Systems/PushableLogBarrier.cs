using System.Collections.Generic;
using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Heavy felled timber barrier that launches rolling on Dash (or repeated melee hits),
    /// bowling through enemies and fragile partitions along its path.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PushableLogBarrier : MonoBehaviour, IDamageable
    {
        [SerializeField] private bool allowMeleeHits = true;
        [SerializeField] private float maxHp = 75f;
        [SerializeField] private int rollDir = 1;
        [SerializeField] private float rollSpeed = 14.5f;
        [SerializeField] private float maxRollDistance = 14f;
        [SerializeField] private bool dropOnEdge = false;
        [SerializeField] private float hitRadius = 1.25f;
        [SerializeField] private float enemyDamage = 35f;
        [SerializeField] private LayerMask enemyLayerMask;
        [SerializeField] private LayerMask groundLayerMask;

        private float _hp;
        private bool _rolling;
        private int _activeDir = 1;
        private float _distanceRolled;
        private float _fallVel;
        private float _fallDistance;
        private Transform _visual;
        private GameObject _solidBlocker;

        private ContactFilter2D _enemyFilter;
        private ContactFilter2D _groundFilter;
        private readonly Collider2D[] _overlapBuf = new Collider2D[8];
        private readonly RaycastHit2D[] _rayBuf = new RaycastHit2D[4];
        private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();

        private void Awake()
        {
            _hp = maxHp;
            _visual = transform.Find("Visual");
            Transform blocker = transform.Find("SolidBlocker");
            if (blocker != null) _solidBlocker = blocker.gameObject;

            _enemyFilter = new ContactFilter2D
            {
                useLayerMask = enemyLayerMask.value != 0,
                layerMask = enemyLayerMask,
                useTriggers = true
            };
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = groundLayerMask.value != 0,
                layerMask = groundLayerMask,
                useTriggers = false
            };
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_rolling || !allowMeleeHits) return;
            _hp -= amount;
            if (_hp <= 0f)
            {
                OrangutanController player = Object.FindAnyObjectByType<OrangutanController>();
                int dir = player != null
                    ? (player.transform.position.x <= transform.position.x ? 1 : -1)
                    : (hitNormal.x < 0f ? -1 : 1);
                Launch(dir);
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryDashLaunch(other);

        private void OnTriggerStay2D(Collider2D other) => TryDashLaunch(other);

        private void TryDashLaunch(Collider2D other)
        {
            if (_rolling) return;
            if (other.TryGetComponent(out OrangutanController player) && player.IsDashing)
            {
                int dir = other.TryGetComponent(out Rigidbody2D prb) && Mathf.Abs(prb.linearVelocity.x) > 0.5f
                    ? (prb.linearVelocity.x >= 0f ? 1 : -1)
                    : (other.transform.position.x <= transform.position.x ? 1 : -1);
                Launch(dir);
            }
        }

        private void Launch(int dir)
        {
            if (_rolling) return;
            _rolling = true;
            _activeDir = dir >= 0 ? 1 : -1;
            if (_solidBlocker != null) _solidBlocker.SetActive(false);

            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.28f, 0.2f);
            }
            GameJuice.Play(SfxId.EnvLogCrash, 0.84f, 0.02f);
            GameJuice.Burst(transform.position, new Color(0.72f, 0.48f, 0.26f, 1f), 12, 5.5f, 0.16f);
        }

        private void Update()
        {
            if (!_rolling) return;

            float dt = Time.deltaTime;
            float stepX = _activeDir * rollSpeed * dt;

            DamageOverlappingTargets();

            if (HasSolidGroundHit(transform.position, new Vector2(_activeDir, 0f), Mathf.Abs(stepX) + 0.9f))
            {
                Destroy(gameObject);
                return;
            }

            float stepY = 0f;
            if (dropOnEdge && !HasSolidGroundHit(transform.position, Vector2.down, 1.35f))
            {
                _fallVel += 28f * dt;
                stepY = -_fallVel * dt;
                _fallDistance += -stepY;
            }
            else
            {
                _fallVel = 0f;
            }

            transform.Translate(stepX, stepY, 0f, Space.World);
            if (_visual != null) _visual.Rotate(0f, 0f, -_activeDir * 520f * dt);

            _distanceRolled += Mathf.Abs(stepX);
            DamageOverlappingTargets();

            if (_distanceRolled >= maxRollDistance || _fallDistance > 12f)
            {
                Destroy(gameObject);
            }
        }

        private void DamageOverlappingTargets()
        {
            int count = Physics2D.OverlapCircle(transform.position, hitRadius, _enemyFilter, _overlapBuf);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlapBuf[i];
                if (col == null || col.gameObject == gameObject) continue;
                if (col.TryGetComponent(out IDamageable dmg) && !_hitTargets.Contains(dmg))
                {
                    _hitTargets.Add(dmg);
                    if (col.TryGetComponent(out Enemy.AxeLumberjack logger) && !logger.IsDefeated)
                    {
                        StyleTracker.RecordStyle("LOG BOWLING!", 200, "env", col.transform.position + Vector3.up * 1.8f);
                    }
                    float dmgAmount = col.GetComponent<BreakableBarrier>() != null ? 100f : enemyDamage;
                    dmg.TakeDamage(dmgAmount, new Vector2(_activeDir, 0f));
                    if (col.TryGetComponent(out IKnockbackable kb))
                    {
                        kb.ApplyHeavyKnockback(new Vector2(_activeDir * 11f, 0f), 0.35f, interruptHeavy: false);
                    }
                }
            }
        }

        private bool HasSolidGroundHit(Vector2 origin, Vector2 dir, float distance)
        {
            if (groundLayerMask.value == 0) return false;
            int count = Physics2D.Raycast(origin, dir, _groundFilter, _rayBuf, distance);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _rayBuf[i].collider;
                if (col != null
                    && !col.usedByEffector
                    && col.GetComponent<PlatformEffector2D>() == null
                    && col.GetComponentInParent<BreakableBarrier>() == null)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
