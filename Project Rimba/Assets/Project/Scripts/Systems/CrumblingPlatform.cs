using System.Collections;
using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Timber platform that shakes briefly when the player lands on top, collapses, then respawns.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CrumblingPlatform : MonoBehaviour
    {
        [SerializeField] private float crumbleDelay = 0.70f;
        [SerializeField] private float respawnDelay = 2.80f;
        [SerializeField] private Transform visualRoot;

        private static readonly Color WarningTint = new Color(0.95f, 0.58f, 0.25f, 1f);
        private static readonly Color WoodDebrisColor = new Color(0.62f, 0.40f, 0.22f, 1f);
        private static readonly Color RespawnDustColor = new Color(0.75f, 0.55f, 0.30f, 0.9f);

        private Collider2D _col;
        private SpriteRenderer[] _renderers;
        private Color[] _baseColors;
        private Vector3 _visualOrigin;
        private WaitForSeconds _respawnWait;
        private bool _triggered;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (visualRoot == null)
            {
                visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
            }

            _visualOrigin = visualRoot.localPosition;
            _renderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _baseColors[i] = _renderers[i].color;
            }

            _respawnWait = new WaitForSeconds(respawnDelay);
        }

        private void OnCollisionEnter2D(Collision2D col)
        {
            TryTrigger(col);
        }

        private void OnCollisionStay2D(Collision2D col)
        {
            TryTrigger(col);
        }

        private void TryTrigger(Collision2D col)
        {
            if (_triggered || _col == null || !_col.enabled) return;
            if (!col.collider.TryGetComponent(out OrangutanController _)) return;
            if (col.collider.bounds.min.y < _col.bounds.max.y - 0.22f) return;

            _triggered = true;
            GameJuice.Play(SfxId.EnvBridgeCreak, 0.72f, 0.02f);
            StartCoroutine(CrumbleRoutine());
        }

        private IEnumerator CrumbleRoutine()
        {
            float elapsed = 0f;
            while (elapsed < crumbleDelay)
            {
                elapsed += Time.deltaTime;
                float shakeX = Mathf.Sin(elapsed * 55f) * 0.06f;
                float shakeY = -Mathf.Abs(Mathf.Cos(elapsed * 40f)) * 0.03f;
                visualRoot.localPosition = _visualOrigin + new Vector3(shakeX, shakeY, 0f);
                ApplyTint(0.55f);
                yield return null;
            }

            visualRoot.localPosition = _visualOrigin;
            ApplyTint(0f);
            _col.enabled = false;
            SetVisualActive(false);

            GameJuice.Play(SfxId.EnvBridgeCollapse, 0.84f, 0.02f);
            GameJuice.Burst(transform.position, WoodDebrisColor, 12, 5.0f, 0.16f);

            yield return _respawnWait;

            SetVisualActive(true);
            _col.enabled = true;
            _triggered = false;
            GameJuice.Burst(transform.position, RespawnDustColor, 6, 3.0f, 0.12f);
        }

        private void ApplyTint(float t)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].color = Color.Lerp(_baseColors[i], WarningTint, t);
                }
            }
        }

        private void SetVisualActive(bool active)
        {
            if (visualRoot != transform)
            {
                visualRoot.gameObject.SetActive(active);
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].enabled = active;
                }
            }
        }
    }
}
