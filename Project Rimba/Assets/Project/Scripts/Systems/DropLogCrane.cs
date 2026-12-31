using System.Collections.Generic;
using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Suspended crane timber bundle whose hit-knot snaps on melee hit, crushing enemies below and leaving a permanent deck.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DropLogCrane : MonoBehaviour, IDamageable
    {
        [SerializeField] private Transform logBundle;
        [SerializeField] private Transform ropeVisual;
        [SerializeField] private float dropGravity = 34f;
        [SerializeField] private float targetLandingY = 2.0f;
        [SerializeField] private bool useTargetLandingY = false;
        [SerializeField] private Vector2 crushBoxSize = new Vector2(3.4f, 1.4f);
        [SerializeField] private LayerMask enemyMask;
        [SerializeField] private LayerMask groundMask;

        private bool _released;
        private bool _landed;
        private float _fallVel;
        private Collider2D _knotCol;
        private Collider2D _bundleDeckCol;
        private ContactFilter2D _enemyFilter;
        private ContactFilter2D _groundFilter;
        private readonly Collider2D[] _crushBuf = new Collider2D[8];
        private readonly RaycastHit2D[] _groundBuf = new RaycastHit2D[4];
        private readonly HashSet<IDamageable> _crushed = new HashSet<IDamageable>();

        private void Awake()
        {
            _knotCol = GetComponent<Collider2D>();
            if (logBundle != null)
            {
                _bundleDeckCol = logBundle.GetComponent<Collider2D>();
                if (_bundleDeckCol != null) _bundleDeckCol.enabled = false;
            }

            _enemyFilter = new ContactFilter2D
            {
                useLayerMask = enemyMask.value != 0,
                layerMask = enemyMask,
                useTriggers = true
            };
            _groundFilter = new ContactFilter2D
            {
                useLayerMask = groundMask.value != 0,
                layerMask = groundMask,
                useTriggers = false
            };
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_released) return;
            _released = true;

            if (_knotCol != null) _knotCol.enabled = false;
            if (ropeVisual != null) ropeVisual.gameObject.SetActive(false);

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
        }

        private void Update()
        {
            if (!_released || _landed || logBundle == null) return;

            float dt = Time.deltaTime;
            _fallVel += dropGravity * dt;
            float dy = _fallVel * dt;

            Vector3 pos = logBundle.position;
            float nextY = pos.y - dy;

            CrushEnemiesAt(pos);

            if (useTargetLandingY && nextY <= targetLandingY)
            {
                FinishLanding(targetLandingY);
                return;
            }

            if (TryGetSolidLandingY(pos, dy + 0.65f, out float hitY))
            {
                FinishLanding(hitY + 0.55f);
                return;
            }

            logBundle.position = new Vector3(pos.x, nextY, pos.z);
        }

        private void CrushEnemiesAt(Vector3 center)
        {
            int count = Physics2D.OverlapBox(center, crushBoxSize, 0f, _enemyFilter, _crushBuf);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _crushBuf[i];
                if (col == null || col.gameObject == gameObject) continue;
                if (col.TryGetComponent(out IDamageable dmg) && !_crushed.Contains(dmg))
                {
                    _crushed.Add(dmg);
                    if (col.TryGetComponent(out Enemy.AxeLumberjack logger) && !logger.IsDefeated)
                    {
                        StyleTracker.RecordStyle("CRANE CRUSH!", 250, "env", col.transform.position + Vector3.up * 1.8f);
                    }
                    dmg.TakeDamage(100f, Vector2.down);
                }
            }
        }

        private bool TryGetSolidLandingY(Vector3 origin, float checkDist, out float hitY)
        {
            hitY = origin.y;
            if (groundMask.value == 0) return false;

            int count = Physics2D.Raycast(origin, Vector2.down, _groundFilter, _groundBuf, checkDist);
            float closest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _groundBuf[i].collider;
                if (col == null || col.usedByEffector || col.GetComponent<PlatformEffector2D>() != null) continue;
                if (logBundle != null && col.transform == logBundle) continue;

                if (_groundBuf[i].distance < closest)
                {
                    closest = _groundBuf[i].distance;
                    hitY = _groundBuf[i].point.y;
                    found = true;
                }
            }
            return found;
        }

        private void FinishLanding(float landY)
        {
            _landed = true;
            Vector3 p = logBundle.position;
            logBundle.position = new Vector3(p.x, landY, p.z);
            CrushEnemiesAt(logBundle.position);
            if (_bundleDeckCol != null) _bundleDeckCol.enabled = true;

            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.28f, 0.18f);
            }
            GameJuice.Play(SfxId.EnvLogCrash, 0.88f, 0.02f);
            GameJuice.Burst(logBundle.position, new Color(0.68f, 0.45f, 0.24f, 1f), 16, 6.2f, 0.17f);
        }
    }
}
