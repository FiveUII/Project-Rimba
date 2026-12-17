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

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            CurrentAdrenaline = 0f;
        }

        private void Update()
        {
            bool healHeld = (Keyboard.current != null && Keyboard.current.eKey.isPressed)
                         || (Mouse.current != null && Mouse.current.middleButton.isPressed);

            bool canHeal = healHeld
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
