using UnityEngine;
using ProjectRimba.Player;
using ProjectRimba.Systems;
using ProjectRimba.UI;

namespace ProjectRimba.Systems
{
    [RequireComponent(typeof(Collider2D))]
    public class AnimalCage : MonoBehaviour, IDamageable
    {
        public enum SkillReward { PythonGrapple, HornbillDoubleJump }

        [SerializeField] private float maxHp = 50f;
        [SerializeField] private SkillReward skillReward = SkillReward.PythonGrapple;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite crackedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private GameObject pythonVisual;

        private float _currentHp;
        private bool _opened;
        private bool _waitingForDialogueClose;
        private SpriteRenderer _sr;
        private Collider2D _col;

        private void OnDisable()
        {
            HudController.OnDialogueClosed -= HandleDialogueClosed;
        }

        private void HandleDialogueClosed()
        {
            if (!_waitingForDialogueClose) return;
            _waitingForDialogueClose = false;
            HudController.OnDialogueClosed -= HandleDialogueClosed;
            if (pythonVisual != null)
            {
                Color burstColor = skillReward == SkillReward.HornbillDoubleJump
                    ? new Color(1f, 0.847f, 0.459f, 1f)
                    : new Color(0.35f, 1f, 0.55f, 1f);
                GameJuice.Burst(pythonVisual.transform.position + Vector3.up * 0.6f, burstColor, 12, 4.8f, 0.16f);
                pythonVisual.SetActive(false);
            }
        }

        private void Awake()
        {
            _currentHp = maxHp;
            _sr = GetComponent<SpriteRenderer>();
            _col = GetComponent<Collider2D>();
            if (_sr != null && closedSprite != null) _sr.sprite = closedSprite;
            if (pythonVisual != null) pythonVisual.SetActive(false);
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_opened) return;

            _currentHp -= amount;
            Debug.Log($"[AnimalCage] Kandang retak! Sisa HP: {Mathf.Max(0f, _currentHp):F0}");

            if (_currentHp > 0f)
            {
                if (_sr != null && crackedSprite != null) _sr.sprite = crackedSprite;
                return;
            }

            _opened = true;
            _waitingForDialogueClose = true;
            HudController.OnDialogueClosed -= HandleDialogueClosed;
            HudController.OnDialogueClosed += HandleDialogueClosed;
            if (_col != null) _col.enabled = false;
            if (_sr != null && openSprite != null) _sr.sprite = openSprite;
            if (pythonVisual != null) pythonVisual.SetActive(true);

            var player = Object.FindAnyObjectByType<OrangutanController>();
            if (player != null)
            {
                if (skillReward == SkillReward.HornbillDoubleJump)
                {
                    player.UnlockHornbillSkill();
                }
                else
                {
                    player.UnlockPythonSkill();
                }
            }
            GameJuice.Play(SfxId.EnvWoodBreak, 0.80f, 0.02f);
            GameJuice.Play(SfxId.EnvCageRescue, 0.88f, 0.0f);
            Color burstColor = skillReward == SkillReward.HornbillDoubleJump
                ? new Color(1f, 0.847f, 0.459f, 1f)
                : new Color(0.35f, 1f, 0.55f, 1f);
            GameJuice.Burst(transform.position + Vector3.up * 1.2f, burstColor, 16, 6f, 0.18f);
            Debug.Log(skillReward == SkillReward.HornbillDoubleJump
                ? "[AnimalCage] Burung Enggang dibebaskan! Double Jump aktif!"
                : "[AnimalCage] Ular Piton dibebaskan! Jangkauan Grapple 2x!");
        }
    }
}
