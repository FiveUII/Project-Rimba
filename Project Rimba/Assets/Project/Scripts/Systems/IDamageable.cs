using UnityEngine;

namespace ProjectRimba.Systems
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 hitNormal);
    }

    public interface IKnockbackable
    {
        void ApplyHeavyKnockback(Vector2 velocity, float dominoDuration, bool interruptHeavy = false);
    }

    public interface IPythonTarget
    {
        bool IsHeavyTarget { get; }
        bool CanBePythonTargeted { get; }
        Vector2 GetPythonAnchorWorld();
        void OnPythonPulled(Vector2 pullTargetWorld, float stunDuration);
        void OnPythonZipped();
    }
}
