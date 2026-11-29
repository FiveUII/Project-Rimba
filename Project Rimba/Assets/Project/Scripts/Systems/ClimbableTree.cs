using UnityEngine;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Marks a Borneo tree trunk collider as climbable (no stamina cost).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ClimbableTree : MonoBehaviour
    {
        [Tooltip("0 = turun/lompat manual (pohon), +1 = auto-mantle kanan, -1 = auto-mantle kiri (akar tebing).")]
        [SerializeField] private int autoMantleDir = 0;

        private Collider2D _col;

        public float TrunkCenterX => _col != null ? _col.bounds.center.x : transform.position.x;
        public Bounds ClimbBounds => _col != null ? _col.bounds : new Bounds(transform.position, Vector3.one);
        public int AutoMantleDir => autoMantleDir;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null) _col.isTrigger = true;
        }
    }
}
