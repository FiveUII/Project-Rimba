using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        [SerializeField] private float knockbackForce = 10f;
        [SerializeField] private bool enableThornGlint;
        [SerializeField] private bool inflictBurn;
        [SerializeField] private bool allowPogo = true;
        [SerializeField] private bool enableFireFlicker;
        [SerializeField] private Sprite[] fireAnimFrames;
        [SerializeField] private float fireAnimFps = 10f;

        public bool AllowPogo => allowPogo;

        private static Sprite _sharedGlintSprite;
        private static float _nextBurnRespawnTime;
        private SpriteRenderer _glintRenderer;
        private SpriteRenderer _selfRenderer;
        private Vector3 _baseScale = Vector3.one;
        private float _glintPhase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sharedGlintSprite = null;
            _nextBurnRespawnTime = 0f;
        }

        private void Start()
        {
            _selfRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            _glintPhase = transform.position.x * 0.7f;

            if (!enableThornGlint) return;

            if (_selfRenderer != null)
            {
                _selfRenderer.color = new Color(1f, 0.88f, 0.84f, 1f);
            }

            EnsureGlintSprite();
            var glintGo = new GameObject("ThornGlint");
            glintGo.transform.SetParent(transform, false);
            glintGo.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            _glintRenderer = glintGo.AddComponent<SpriteRenderer>();
            _glintRenderer.sprite = _sharedGlintSprite;
            _glintRenderer.sortingOrder = 4;
            _glintRenderer.enabled = false;
        }

        private void Update()
        {
            if (enableFireFlicker)
            {
                if (fireAnimFrames != null && fireAnimFrames.Length > 0 && _selfRenderer != null)
                {
                    int idx = Mathf.FloorToInt(Time.time * fireAnimFps + _glintPhase * 3.1f) % fireAnimFrames.Length;
                    if (idx < 0) idx += fireAnimFrames.Length;
                    _selfRenderer.sprite = fireAnimFrames[idx];
                    float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f + _glintPhase * 2.5f);
                    transform.localScale = new Vector3(_baseScale.x, _baseScale.y * Mathf.Lerp(0.96f, 1.05f, breath), _baseScale.z);
                    _selfRenderer.color = Color.Lerp(new Color(1f, 0.92f, 0.86f, 1f), Color.white, breath);
                }
                else
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 11f + _glintPhase * 3.1f);
                    transform.localScale = new Vector3(_baseScale.x, _baseScale.y * Mathf.Lerp(0.90f, 1.14f, wave), _baseScale.z);
                    if (_selfRenderer != null)
                    {
                        _selfRenderer.color = Color.Lerp(new Color(1f, 0.86f, 0.76f, 1f), Color.white, wave);
                    }
                }
            }

            if (!enableThornGlint || _glintRenderer == null) return;

            float cycle = Mathf.Repeat(Time.time + _glintPhase, 2.4f);
            if (cycle < 0.24f)
            {
                float wave = Mathf.Sin((cycle / 0.24f) * Mathf.PI);
                _glintRenderer.enabled = true;
                _glintRenderer.color = new Color(1f, 1f, 1f, wave * 0.92f);
                float scale = Mathf.Lerp(0.65f, 1.05f, wave);
                _glintRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            }
            else if (_glintRenderer.enabled)
            {
                _glintRenderer.enabled = false;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryDamage(collision.collider, collision.GetContact(0).normal);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Vector2 normal = ((Vector2)other.transform.position - (Vector2)transform.position).normalized;
            TryDamage(other, normal);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!inflictBurn) return;
            Vector2 normal = ((Vector2)other.transform.position - (Vector2)transform.position).normalized;
            TryDamage(other, normal);
        }

        private void TryDamage(Collider2D col, Vector2 normal)
        {
            if (col.gameObject.layer != LayerMask.NameToLayer("PlayerBody")) return;
            if (allowPogo && col.TryGetComponent(out OrangutanController ctrl) && ctrl.TryConsumePogoFromHazard(transform.position))
            {
                return;
            }
            if (inflictBurn && Time.time < _nextBurnRespawnTime) return;

            if (col.TryGetComponent(out IDamageable target))
            {
                target.TakeDamage(1f, normal);
            }
            if (inflictBurn)
            {
                col.TryGetComponent(out PlayerHealth health);
                if (health != null)
                {
                    health.ApplyBurn();
                    if (health.CurrentSegments <= 0) return;
                }

                _nextBurnRespawnTime = Time.time + 0.45f;
                if (col.TryGetComponent(out OrangutanController burnPlayerCtrl))
                {
                    burnPlayerCtrl.ResetMovementState();
                    burnPlayerCtrl.RefreshAirJump();
                    if (health != null) health.GrantBriefInvincibility(1.35f);

                    float dir = col.transform.localScale.x < 0f ? -1f : 1f;
                    float launchX = FireChaseWall.IsChaseActive ? 11.5f : dir * 6.5f;
                    if (col.TryGetComponent(out Rigidbody2D bounceRb))
                    {
                        bounceRb.linearVelocity = new Vector2(launchX, 19.5f);
                    }
                    GameJuice.Play(SfxId.EnvFireHit, 0.78f, 0.04f);
                    GameJuice.Burst(col.transform.position, new Color(1f, 0.58f, 0.22f, 1f), 14, 6.2f, 0.18f);
                }
                return;
            }

            if (col.TryGetComponent(out OrangutanController playerCtrl))
            {
                playerCtrl.RefreshAirJump();
            }
            if (col.TryGetComponent(out Rigidbody2D rb) && rb.linearVelocity.y < knockbackForce)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, knockbackForce);
            }
        }

        private static void EnsureGlintSprite()
        {
            if (_sharedGlintSprite != null) return;

            const int size = 5;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color tip = new Color(0.710f, 0.184f, 0.208f, 1f);
            Color arm = new Color(0.902f, 0.306f, 0.306f, 1f);
            Color core = new Color(1f, 0.847f, 0.459f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++) tex.SetPixel(x, y, clear);
            }
            tex.SetPixel(2, 2, core);
            tex.SetPixel(2, 1, arm); tex.SetPixel(2, 3, arm);
            tex.SetPixel(1, 2, arm); tex.SetPixel(3, 2, arm);
            tex.SetPixel(2, 0, tip); tex.SetPixel(2, 4, tip);
            tex.SetPixel(0, 2, tip); tex.SetPixel(4, 2, tip);
            tex.Apply();

            _sharedGlintSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
