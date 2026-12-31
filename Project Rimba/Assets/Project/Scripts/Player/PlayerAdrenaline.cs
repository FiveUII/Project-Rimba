using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRimba.Player
{
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerAdrenaline : MonoBehaviour
    {
        [SerializeField] private OrangutanController playerController;
        [SerializeField] private float maxAdrenaline = 100f;
        [SerializeField] private float healCost = 40f;
        [SerializeField] private float healHoldDuration = 1.5f;

        public event Action<float, float> OnAdrenalineChanged;
        public event Action<float> OnHealProgress;

        public float CurrentAdrenaline { get; private set; }
        public float MaxAdrenaline => maxAdrenaline;
        public bool IsHealing { get; private set; }

        private PlayerHealth _health;
        private float _healTimer;
        private float _healLockoutUntil;
        private float _healVfxTimer;

        private void Awake()
        {
            healHoldDuration = Systems.GameDifficulty.HealHoldDuration;
            healCost = Systems.GameDifficulty.HealCost;
            _health = GetComponent<PlayerHealth>();
            CurrentAdrenaline = 0f;
        }

        private void OnEnable()
        {
            if (_health != null) _health.OnDamaged += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            if (_health != null) _health.OnDamaged -= HandlePlayerDamaged;
        }

        private void HandlePlayerDamaged()
        {
            if (IsHealing || _healTimer > 0f)
            {
                IsHealing = false;
                _healTimer = 0f;
                _healLockoutUntil = Time.time + 0.45f;
                OnHealProgress?.Invoke(0f);
                Systems.GameJuice.Burst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.45f, 0.35f, 1f), 8, 4.5f, 0.14f);
            }
        }

        private void Update()
        {
            bool healHeld = (Keyboard.current != null && Keyboard.current.eKey.isPressed)
                         || (Mouse.current != null && Mouse.current.middleButton.isPressed);

            bool canHeal = healHeld
                        && Time.time >= _healLockoutUntil
                        && (playerController == null || playerController.IsGrounded || playerController.IsGrappling || playerController.IsClimbing)
                        && CurrentAdrenaline >= healCost
                        && (_health.CurrentSegments < _health.MaxSegments || _health.IsBurning);

            if (!canHeal)
            {
                IsHealing = false;
                if (_healTimer > 0f)
                {
                    _healTimer = 0f;
                    OnHealProgress?.Invoke(0f);
                }
                return;
            }

            IsHealing = true;
            _healVfxTimer -= Time.deltaTime;
            if (_healVfxTimer <= 0f)
            {
                _healVfxTimer = 0.22f;
                Systems.GameJuice.Burst(transform.position + Vector3.up * 0.5f, new Color(0.42f, 0.90f, 0.48f, 1f), 3, 2.2f, 0.16f);
            }

            _healTimer += Time.deltaTime;
            OnHealProgress?.Invoke(Mathf.Clamp01(_healTimer / healHoldDuration));

            if (_healTimer >= healHoldDuration)
            {
                _healTimer = 0f;
                CurrentAdrenaline = Mathf.Max(0f, CurrentAdrenaline - healCost);
                if (_health.CurrentSegments < _health.MaxSegments)
                {
                    _health.Heal(1);
                }
                else
                {
                    _health.ExtinguishBurn();
                }
                Systems.GameJuice.Play(Systems.SfxId.OuHeal, 0.82f, 0.0f);
                OnAdrenalineChanged?.Invoke(CurrentAdrenaline, maxAdrenaline);
                OnHealProgress?.Invoke(0f);
            }
        }

        public void AddAdrenaline(float amount)
        {
            if (amount <= 0f) return;

            CurrentAdrenaline = Mathf.Min(maxAdrenaline, CurrentAdrenaline + amount);
            OnAdrenalineChanged?.Invoke(CurrentAdrenaline, maxAdrenaline);
        }

        public bool TrySpendAdrenaline(float amount)
        {
            if (amount <= 0f || CurrentAdrenaline < amount) return false;

            CurrentAdrenaline -= amount;
            OnAdrenalineChanged?.Invoke(CurrentAdrenaline, maxAdrenaline);
            return true;
        }
    }
}
