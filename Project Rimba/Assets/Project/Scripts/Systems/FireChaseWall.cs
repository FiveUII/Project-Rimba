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
        [SerializeField] private float lethalCoreOffsetX = 0.2f;

        [Header("Animated Fire Wall")]
        [SerializeField] private Sprite[] wallAnimFrames;
        [SerializeField] private float wallAnimFps = 10f;

        private bool _active;
        private float _currentSpeed;
        private float _nextContactTime;
        private float _emberTimer;
        private float _tremorTimer;
        private SpriteRenderer[] _flameRenderers;
        private Color[] _flameBaseColors;
        private int[] _flameFrameOffsets;
        private Texture2D _backdropTex;
        private Sprite _backdropSprite;
        private Camera _mainCam;
        private CameraFollow2D _camFollow;
        private PlayerHealth _playerHealth;

        private static FireChaseWall _activeInstance;

        public static bool IsChaseActive =>
            _activeInstance != null
            && _activeInstance._active
            && _activeInstance.transform.position.x < _activeInstance.stopAtX;

        private static readonly Color EmberColor = new Color(1f, 0.48f, 0.16f, 1f);

        private struct FlameTier
        {
            public float LocalY;
            public float X0;
            public float X1;
            public float X2;
            public float ScaleX;
            public float ScaleY;
            public int Order0;
            public int Order1;
            public int Order2;
            public Color Tint;

            public FlameTier(float localY, float x0, float x1, float x2, float sx, float sy, int o0, int o1, int o2, Color tint)
            {
                LocalY = localY;
                X0 = x0; X1 = x1; X2 = x2;
                ScaleX = sx; ScaleY = sy;
                Order0 = o0; Order1 = o1; Order2 = o2;
                Tint = tint;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeInstance = null;
        }

        private void Awake()
        {
            _activeInstance = this;
            baseSpeed *= GameDifficulty.FireWallSpeedMultiplier;
            minSpeed *= GameDifficulty.FireWallSpeedMultiplier;
            catchUpSpeed *= GameDifficulty.FireWallSpeedMultiplier;
            _currentSpeed = baseSpeed;
            _mainCam = Camera.main;
            if (_mainCam != null) _mainCam.TryGetComponent(out _camFollow);
            if (playerTransform != null) playerTransform.TryGetComponent(out _playerHealth);

            if (TryGetComponent(out BoxCollider2D boxCol))
            {
                boxCol.offset = new Vector2(-12.0f, 10f);
                boxCol.size = new Vector2(30.0f, 52f);
            }

            BuildLayeredInfernoWall();
        }

        private void BuildLayeredInfernoWall()
        {
            SpriteRenderer[] existing = GetComponentsInChildren<SpriteRenderer>(true);
            Sprite baseSprite = (wallAnimFrames != null && wallAnimFrames.Length > 0)
                ? wallAnimFrames[0]
                : (existing != null && existing.Length > 0 ? existing[0].sprite : null);

            BuildInfernoBackdrop();

            var tiers = new[]
            {
                new FlameTier(-14.8f,  2.1f, -1.5f, -5.2f, 2.45f, 3.05f, 19, 18, 17, new Color(1.00f, 0.88f, 0.74f, 1.00f)),
                new FlameTier( -8.0f,  1.9f, -1.7f, -5.4f, 2.40f, 3.00f, 17, 16, 15, new Color(1.00f, 0.96f, 0.90f, 1.00f)),
                new FlameTier(  5.0f,  1.1f, -2.5f, -6.2f, 2.45f, 2.95f, 13, 12, 11, new Color(0.98f, 0.82f, 0.68f, 0.98f)),
                new FlameTier( 11.8f,  0.2f, -3.6f, -7.4f, 2.55f, 3.00f, 11, 10,  9, new Color(0.86f, 0.58f, 0.46f, 0.96f)),
                new FlameTier( 18.6f, -0.8f, -4.8f, -8.6f, 2.70f, 3.05f,  9,  8,  8, new Color(0.70f, 0.40f, 0.35f, 0.92f)),
            };

            int existingCount = existing != null ? existing.Length : 0;
            int totalFlames = existingCount + (baseSprite != null ? tiers.Length * 3 : 0);
            _flameRenderers = new SpriteRenderer[totalFlames];
            _flameBaseColors = new Color[totalFlames];
            _flameFrameOffsets = new int[totalFlames];

            int idx = 0;
            for (int i = 0; i < existingCount; i++)
            {
                _flameRenderers[idx] = existing[i];
                _flameBaseColors[idx] = existing[i] != null ? existing[i].color : Color.white;
                _flameFrameOffsets[idx] = idx * 3;
                idx++;
            }

            if (baseSprite != null)
            {
                for (int t = 0; t < tiers.Length; t++)
                {
                    FlameTier tier = tiers[t];
                    float[] xs = { tier.X0, tier.X1, tier.X2 };
                    int[] orders = { tier.Order0, tier.Order1, tier.Order2 };
                    for (int c = 0; c < 3; c++)
                    {
                        var go = new GameObject($"WallFlame_T{t}_{c}");
                        go.transform.SetParent(transform, false);
                        go.transform.localPosition = new Vector3(xs[c], tier.LocalY, 0f);
                        go.transform.localScale = new Vector3(tier.ScaleX, tier.ScaleY, 1f);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = baseSprite;
                        sr.sortingOrder = orders[c];
                        sr.color = tier.Tint;
                        sr.flipX = (c == 2 && (t % 2 == 1));
                        _flameRenderers[idx] = sr;
                        _flameBaseColors[idx] = tier.Tint;
                        _flameFrameOffsets[idx] = idx * 3;
                        idx++;
                    }
                }
            }
        }

        private void BuildInfernoBackdrop()
        {
            const int w = 16;
            const int h = 32;
            _backdropTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color deepCrimson = new Color(0.549f, 0.118f, 0.055f, 1f);   // #8C1E0E
            Color brightRed = new Color(0.878f, 0.282f, 0.078f, 1f);     // #E04814
            Color hotOrange = new Color(1.000f, 0.541f, 0.169f, 1f);     // #FF8A2B
            Color upperCrimson = new Color(0.620f, 0.157f, 0.078f, 1f);  // #9E2814
            Color darkSmoke = new Color(0.149f, 0.067f, 0.078f, 1f);     // #261114

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color rowColor;
                if (v < 0.25f) rowColor = Color.Lerp(deepCrimson, brightRed, v / 0.25f);
                else if (v < 0.50f) rowColor = Color.Lerp(brightRed, hotOrange, (v - 0.25f) / 0.25f);
                else if (v < 0.78f) rowColor = Color.Lerp(hotOrange, upperCrimson, (v - 0.50f) / 0.28f);
                else rowColor = Color.Lerp(upperCrimson, darkSmoke, (v - 0.78f) / 0.22f);

                int jag = ((y * 7 + (y >> 1) * 3) % 3);
                for (int x = 0; x < w; x++)
                {
                    float alpha = 1f;
                    if (x >= 12)
                    {
                        int edge = 15 - x;
                        if (edge == 0) alpha = (jag == 0) ? 0.45f : 0f;
                        else if (edge == 1) alpha = (jag == 2) ? 0.35f : 0.75f;
                        else if (edge == 2) alpha = 0.88f;
                        else alpha = 0.96f;
                    }
                    _backdropTex.SetPixel(x, y, new Color(rowColor.r, rowColor.g, rowColor.b, alpha));
                }
            }
            _backdropTex.Apply();

            _backdropSprite = Sprite.Create(_backdropTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            var bgGo = new GameObject("Inferno_Backdrop");
            bgGo.transform.SetParent(transform, false);
            bgGo.transform.localPosition = new Vector3(-14.5f, 10f, 0f);
            bgGo.transform.localScale = new Vector3(32f, 29f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = _backdropSprite;
            bgSr.sortingOrder = 7;
        }

        private void OnDestroy()
        {
            if (_backdropSprite != null) Destroy(_backdropSprite);
            if (_backdropTex != null) Destroy(_backdropTex);
            if (_activeInstance == this) _activeInstance = null;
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

            if (playerTransform.position.x <= transform.position.x + lethalCoreOffsetX)
            {
                if (_playerHealth == null) playerTransform.TryGetComponent(out _playerHealth);
                if (_playerHealth != null && _playerHealth.CurrentSegments > 0)
                {
                    KillPlayerInFireCore(_playerHealth, playerTransform.position);
                    return;
                }
            }

            _emberTimer -= Time.deltaTime;
            if (_emberTimer <= 0f)
            {
                _emberTimer = 0.065f;
                float centerY = _mainCam != null ? _mainCam.transform.position.y : transform.position.y + 4f;
                float ry = Random.Range(centerY - 9.5f, centerY + 11.5f);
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
            if (_flameRenderers == null) return;
            float t = Time.time;
            bool hasAnim = wallAnimFrames != null && wallAnimFrames.Length > 0;
            int frameCount = hasAnim ? wallAnimFrames.Length : 1;
            int baseFrame = hasAnim ? Mathf.FloorToInt(t * wallAnimFps) % frameCount : 0;
            if (baseFrame < 0) baseFrame += frameCount;

            for (int i = 0; i < _flameRenderers.Length; i++)
            {
                var sr = _flameRenderers[i];
                if (sr == null) continue;
                if (hasAnim)
                {
                    sr.sprite = wallAnimFrames[(baseFrame + _flameFrameOffsets[i]) % frameCount];
                }
                Color baseCol = _flameBaseColors[i];
                float wave = 0.5f + 0.5f * Mathf.Sin(t * 9.5f + i * 0.9f);
                float mul = Mathf.Lerp(0.86f, 1.06f, wave);
                sr.color = new Color(
                    Mathf.Clamp01(baseCol.r * mul),
                    Mathf.Clamp01(baseCol.g * mul),
                    Mathf.Clamp01(baseCol.b * mul),
                    baseCol.a);
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryBurnPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => TryBurnPlayer(other);

        private void TryBurnPlayer(Collider2D other)
        {
            if (!_active) return;
            if (!other.TryGetComponent(out PlayerHealth hp) || hp.CurrentSegments <= 0) return;

            if (other.transform.position.x <= transform.position.x + lethalCoreOffsetX)
            {
                KillPlayerInFireCore(hp, other.transform.position);
                return;
            }

            if (Time.time < _nextContactTime) return;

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

        private void KillPlayerInFireCore(PlayerHealth hp, Vector3 pos)
        {
            GameJuice.Play(SfxId.EnvFireHit, 0.95f, 0.02f);
            GameJuice.Burst(pos + Vector3.up * 0.8f, EmberColor, 22, 8f, 0.22f);
            hp.InstantKill();
        }
    }
}
