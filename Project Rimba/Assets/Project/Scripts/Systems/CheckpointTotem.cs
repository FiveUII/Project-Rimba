using System.Collections;
using UnityEngine;
using ProjectRimba.Player;

namespace ProjectRimba.Systems
{
    /// <summary>
    /// Forest checkpoint totem that saves respawn position, tops up health/adrenaline once, and shows a brief confirmation banner.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CheckpointTotem : MonoBehaviour
    {
        public static bool HasActiveCheckpoint { get; private set; }
        public static Vector2 ActiveCheckpointPos { get; private set; }

        [SerializeField] private SpriteRenderer flameGlow;

        private SpriteRenderer _sprite;
        private bool _activated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ClearCheckpoint();
        }

        public static void ClearCheckpoint()
        {
            HasActiveCheckpoint = false;
            ActiveCheckpointPos = Vector2.zero;
        }

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            if (flameGlow != null) flameGlow.color = new Color(0.55f, 0.72f, 0.55f, 0.7f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated || !other.TryGetComponent(out OrangutanController _)) return;

            _activated = true;
            HasActiveCheckpoint = true;
            ActiveCheckpointPos = (Vector2)transform.position + Vector2.up * 1.15f;

            if (_sprite != null) _sprite.color = new Color(0.78f, 1f, 0.82f, 1f);
            if (flameGlow != null) flameGlow.color = new Color(0.35f, 1f, 0.55f, 1f);

            if (other.TryGetComponent(out PlayerHealth hp) && hp.CurrentSegments < hp.MaxSegments)
            {
                hp.Heal(1);
            }
            if (other.TryGetComponent(out PlayerAdrenaline adr))
            {
                adr.AddAdrenaline(25f);
            }

            GameJuice.Play(SfxId.EnvCheckpoint, 0.82f, 0.0f);
            GameJuice.Burst(transform.position + Vector3.up * 0.9f, new Color(0.45f, 1f, 0.55f, 1f), 14, 6f, 0.18f);
            StartCoroutine(ShowActivationBannerRoutine());
        }

        private static IEnumerator ShowActivationBannerRoutine()
        {
            TutorialZone.SetOverrideBanner("CHECKPOINT RIMBA AKTIF", "Jika tumbang di Zona C, kamu bangkit di sini!");
            yield return new WaitForSecondsRealtime(2.5f);
            TutorialZone.ClearOverrideBanner();
        }
    }
}
