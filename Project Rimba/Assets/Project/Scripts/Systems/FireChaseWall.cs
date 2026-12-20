using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Advancing Karhutla wildfire wall chasing the player across the Stage 1-3 escape obby.
    /// Deals heavy damage (3 HP = 2-hit KO from full 5 HP) with adaptive rubber-banding.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FireChaseWall : MonoBehaviour
    {
        [Header("Chase Tuning")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private float activateAtPlayerX = 8.0f;
        [SerializeField] private float stopAtX = 382.0f;
        [SerializeField] private float baseSpeed = 7.2f;
        [SerializeField] private float minSpeed = 6.0f;
        [SerializeField] private float catchUpSpeed = 10.5f;
        [SerializeField] private float wallDamage = 3f;
        [SerializeField] private float contactCooldown = 1.0f;

        [Header("Animated Fire Wall")]
        [SerializeField] private Sprite[] wallAnimFrames;
        [SerializeField] private float wallAnimFps = 10f;

        private bool _active;
        private float _currentSpeed;
        private float _nextContactTime;
        private float _emberTimer;
        private float _tremorTimer;
        private SpriteRenderer[] _fireRenderers;
        private CameraFollow2D _camFollow;

        private static readonly Color EmberColor = new Color(1f, 0.48f, 0.16f, 1f);

        private void Awake()
        {
            _fireRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _currentSpeed = baseSpeed;
            if (Camera.main != null) Camera.main.TryGetComponent(out _camFollow);
        }

        private void Update()
        {
            AnimateWallFlames();

            if (playerTransform == null) return;
            if (playerTransform.TryGetComponent(out OrangutanController ctrl) && ctrl.IsDead) return;

            if (!_active)
            {
                if (playerTransform.position.x >= activateAtPlayerX)
                {
                    _active = true;
                    _currentSpeed = baseSpeed;
                }
                return;
            }

            if (transform.position.x >= stopAtX) return;

            float lead = playerTransform.position.x - transform.position.x;
            float targetSpeed = lead > 16f ? catchUpSpeed : (lead < 6f ? minSpeed : baseSpeed);
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, 6.5f * Time.deltaTime);

            float nextX = Mathf.Min(stopAtX, transform.position.x + _currentSpeed * Time.deltaTime);
            transform.position = new Vector3(nextX, transform.position.y, transform.position.z);

            _emberTimer -= Time.deltaTime;
            if (_emberTimer <= 0f)
            {
                _emberTimer = 0.09f;
                float ry = Random.Range(0.5f, 14.0f);
                GameJuice.Burst(new Vector3(transform.position.x + 2.2f, ry, 0f), EmberColor, 4, 5.2f, 0.16f);
            }

            if (lead < 10f && _camFollow != null)
            {
                _tremorTimer -= Time.deltaTime;
                if (_tremorTimer <= 0f)
                {
                    _tremorTimer = 0.25f;
                    _camFollow.Shake(0.08f, 0.12f);
                }
            }
        }

        private void AnimateWallFlames()
        {
            if (_fireRenderers == null) return;
            float t = Time.time;
            bool hasAnim = wallAnimFrames != null && wallAnimFrames.Length > 0;
            int baseFrame = hasAnim ? Mathf.FloorToInt(t * wallAnimFps) % wallAnimFrames.Length : 0;
            if (baseFrame < 0) baseFrame += wallAnimFrames.Length;

            for (int i = 0; i < _fireRenderers.Length; i++)
            {
                var sr = _fireRenderers[i];
                if (sr == null) continue;
                if (hasAnim)
                {
                    sr.sprite = wallAnimFrames[(baseFrame + i) % wallAnimFrames.Length];
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 9f + i * 0.9f);
                    sr.color = Color.Lerp(new Color(1f, 0.88f, 0.80f, 0.98f), Color.white, wave);
                }
                else
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 10.5f + i * 0.9f);
                    sr.color = Color.Lerp(new Color(1f, 0.72f, 0.42f, 0.95f), Color.white, wave);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryBurnPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => TryBurnPlayer(other);

        private void TryBurnPlayer(Collider2D other)
        {
            if (!_active || Time.time < _nextContactTime) return;
            if (!other.TryGetComponent(out PlayerHealth hp) || hp.CurrentSegments <= 0) return;

            _nextContactTime = Time.time + contactCooldown;
            hp.TakeDamage(wallDamage, Vector2.right);
            hp.ApplyBurn();

            GameJuice.Play(SfxId.EnvFireHit, 0.88f, 0.02f);
            GameJuice.Burst(other.transform.position + Vector3.up * 0.8f, EmberColor, 16, 7f, 0.18f);
            if (_camFollow == null && Camera.main != null) Camera.main.TryGetComponent(out _camFollow);
            if (_camFollow != null) _camFollow.Shake(0.32f, 0.22f);

            if (hp.CurrentSegments > 0 && other.TryGetComponent(out Rigidbody2D rb))
            {
                if (other.TryGetComponent(out OrangutanController ctrl)) ctrl.RefreshAirJump();
                rb.linearVelocity = new Vector2(13.5f, 11.5f);
            }
        }
    }
}
