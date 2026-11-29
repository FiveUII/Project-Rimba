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
        private void Awake()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer != LayerMask.NameToLayer("PlayerBody")) return;

            if (other.TryGetComponent(out PlayerHealth health))
            {
                health.TakeDamage(1f, Vector2.up);
                if (health.CurrentSegments <= 0) return;
            }

            if (other.TryGetComponent(out OrangutanController ctrl))
            {
                ctrl.ResetMovementState();
                Vector2 safePos = ctrl.LastSafePosition + Vector2.up * 0.15f;
                if (other.TryGetComponent(out Rigidbody2D rb))
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.position = safePos;
                }
                else
                {
                    other.transform.position = safePos;
                }
            }
        }
    }
}
