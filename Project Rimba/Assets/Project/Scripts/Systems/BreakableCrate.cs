using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Destructible logger supply crate rewarding Adrenaline and optional 1-segment heal on melee, Charge, or rolling log impact.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BreakableCrate : MonoBehaviour, IDamageable
    {
        [SerializeField] private float adrenalineReward = 35f;
        [SerializeField] private bool healOnBreak = false;

        private bool _broken;

        public void TakeDamage(float amount, Vector2 hitNormal) => Break();

        private void OnTriggerEnter2D(Collider2D other) => TryAutoBreak(other);

        private void OnTriggerStay2D(Collider2D other) => TryAutoBreak(other);

        private void TryAutoBreak(Collider2D other)
        {
            if (_broken) return;
            if ((other.TryGetComponent(out OrangutanController player) && player.IsDashing)
                || other.TryGetComponent<PushableLogBarrier>(out _))
            {
                Break();
            }
        }

        private void Break()
        {
            if (_broken) return;
            _broken = true;

            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            var adr = Object.FindAnyObjectByType<PlayerAdrenaline>();
            if (adr != null && adrenalineReward > 0f)
            {
                adr.AddAdrenaline(adrenalineReward);
            }
            if (healOnBreak)
            {
                var hp = Object.FindAnyObjectByType<PlayerHealth>();
                if (hp != null && hp.CurrentSegments < hp.MaxSegments)
                {
                    hp.Heal(1);
                }
            }

            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D camFollow))
            {
                camFollow.Shake(0.15f, 0.09f);
            }

            Vector3 center = transform.position + Vector3.up * 0.55f;
            GameJuice.Play(SfxId.EnvWoodBreak, 0.80f, 0.02f);
            GameJuice.Play(SfxId.EnvCrateReward, 0.68f, 0.0f);
            GameJuice.Burst(center, new Color(0.68f, 0.44f, 0.24f, 1f), 10, 5.5f, 0.16f);
            GameJuice.Burst(center, new Color(0.45f, 1f, 0.55f, 1f), 8, 6.2f, 0.14f);

            Destroy(gameObject);
        }
    }
}
