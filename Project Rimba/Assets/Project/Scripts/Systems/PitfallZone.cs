using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Trigger at the bottom of logging chasms: deals 1 HP and respawns player at last safe ground.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PitfallZone : MonoBehaviour
    {
        private float _nextTriggerTime;

        private void Awake()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandlePitfall(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandlePitfall(other);
        }

        private void HandlePitfall(Collider2D other)
        {
            if (Time.time < _nextTriggerTime) return;
            if (other.gameObject.layer != LayerMask.NameToLayer("PlayerBody")) return;

            _nextTriggerTime = Time.time + 0.25f;

            if (other.TryGetComponent(out PlayerHealth health))
            {
                health.TakeDamage(1f, Vector2.up);
                if (health.CurrentSegments <= 0) return;
            }

            if (other.TryGetComponent(out OrangutanController ctrl))
            {
                ctrl.ResetMovementState();
                ctrl.RefreshAirJump();
                Vector2 safePos = ctrl.GetSafeRespawnPosition() + Vector2.up * 0.2f;
                if (other.TryGetComponent(out Rigidbody2D rb))
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.position = safePos;
                }
                other.transform.position = safePos;
                Physics2D.SyncTransforms();
            }
        }
    }
}
