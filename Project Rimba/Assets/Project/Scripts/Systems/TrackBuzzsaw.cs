using UnityEngine;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Sawmill circular buzzsaw patrolling along a floor track. Pair with Hazard on Default layer for pogoing.
    /// </summary>
    public class TrackBuzzsaw : MonoBehaviour
    {
        [SerializeField] private Vector2 localPointA = new Vector2(-3f, 0f);
        [SerializeField] private Vector2 localPointB = new Vector2(3f, 0f);
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField] private float endPause = 0.25f;
        [SerializeField] private float spinSpeed = -540f;
        [SerializeField] private Transform bladeVisual;

        private Vector3 _worldA;
        private Vector3 _worldB;
        private bool _goingToB = true;
        private float _pauseTimer;

        private void Awake()
        {
            Vector3 origin = transform.position;
            _worldA = origin + (Vector3)localPointA;
            _worldB = origin + (Vector3)localPointB;
            if (bladeVisual == null) bladeVisual = transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (bladeVisual != null)
            {
                bladeVisual.Rotate(0f, 0f, spinSpeed * dt);
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                return;
            }

            Vector3 target = _goingToB ? _worldB : _worldA;
            transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * dt);
            if ((transform.position - target).sqrMagnitude <= 0.0004f)
            {
                transform.position = target;
                _goingToB = !_goingToB;
                _pauseTimer = endPause;
            }
        }
    }
}
