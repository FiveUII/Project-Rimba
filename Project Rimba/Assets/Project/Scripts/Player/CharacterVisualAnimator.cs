using UnityEngine;
using ProjectRimba.Enemy;

namespace ProjectRimba.Player
{
    /// <summary>
    /// Drives Animator parameters on a child Visual object for either OrangutanController or AxeLumberjack.
    /// Keeps animation transforms isolated from root physics colliders.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterVisualAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsGrapplingHash = Animator.StringToHash("IsGrappling");
        private static readonly int IsClimbingHash = Animator.StringToHash("IsClimbing");
        private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
        private static readonly int VelYHash = Animator.StringToHash("VelY");
        private static readonly int ClimbSpeedHash = Animator.StringToHash("ClimbSpeed");
        private static readonly int IsWindingUpHash = Animator.StringToHash("IsWindingUp");
        private static readonly int IsHealingHash = Animator.StringToHash("IsHealing");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int AttackUpHash = Animator.StringToHash("AttackUp");
        private static readonly int AttackDownHash = Animator.StringToHash("AttackDown");
        private static readonly int ThrowHash = Animator.StringToHash("Throw");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int IsDefeatedHash = Animator.StringToHash("IsDefeated");
        private static readonly int DefeatHash = Animator.StringToHash("Defeat");

        private Animator _animator;
        private OrangutanController _player;
        private PlayerHealth _playerHealth;
        private PlayerAdrenaline _playerAdrenaline;
        private Rigidbody2D _playerRb;
        private AxeLumberjack _lumberjack;
        private SpriteRenderer _sprite;
        private SpriteRenderer _healGlowSr;
        private float _healGlowTimer;
        private float _hurtFlashTimer;
        private float _invincibilityBlinkTimer;
        private bool _hasIsClimbing;
        private bool _hasIsDashing;
        private bool _hasVelY;
        private bool _hasClimbSpeed;
        private bool _hasThrow;
        private bool _hasIsDefeated;
        private bool _hasDefeat;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (_animator != null)
            {
                foreach (var p in _animator.parameters)
                {
                    if (p.nameHash == IsClimbingHash) _hasIsClimbing = true;
                    else if (p.nameHash == IsDashingHash) _hasIsDashing = true;
                    else if (p.nameHash == VelYHash) _hasVelY = true;
                    else if (p.nameHash == ClimbSpeedHash) _hasClimbSpeed = true;
                    else if (p.nameHash == ThrowHash) _hasThrow = true;
                    else if (p.nameHash == IsDefeatedHash) _hasIsDefeated = true;
                    else if (p.nameHash == DefeatHash) _hasDefeat = true;
                }
            }
            _sprite = GetComponentInChildren<SpriteRenderer>();
            _player = GetComponentInParent<OrangutanController>();
            _playerHealth = GetComponentInParent<PlayerHealth>();
            _playerAdrenaline = GetComponentInParent<PlayerAdrenaline>();
            _playerRb = GetComponentInParent<Rigidbody2D>();
            _lumberjack = GetComponentInParent<AxeLumberjack>();

            if (_player != null && _sprite != null)
            {
                var glowGo = new GameObject("HealGlow_Visual");
                glowGo.transform.SetParent(transform, false);
                _healGlowSr = glowGo.AddComponent<SpriteRenderer>();
                _healGlowSr.sortingOrder = _sprite.sortingOrder - 1;
                _healGlowSr.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_player != null) _player.OnAttack += HandlePlayerAttack;
            if (_playerHealth != null)
            {
                _playerHealth.OnDamaged += HandleHurt;
                _playerHealth.OnHealed += HandleHealed;
            }
            if (_lumberjack != null)
            {
                _lumberjack.OnAttack += HandleAttack;
                _lumberjack.OnThrow += HandleThrow;
                _lumberjack.OnHurt += HandleHurt;
                _lumberjack.OnDefeated += HandleDefeated;
            }
        }

        private void OnDisable()
        {
            if (_player != null) _player.OnAttack -= HandlePlayerAttack;
            if (_playerHealth != null)
            {
                _playerHealth.OnDamaged -= HandleHurt;
                _playerHealth.OnHealed -= HandleHealed;
            }
            if (_lumberjack != null)
            {
                _lumberjack.OnAttack -= HandleAttack;
                _lumberjack.OnThrow -= HandleThrow;
                _lumberjack.OnHurt -= HandleHurt;
                _lumberjack.OnDefeated -= HandleDefeated;
            }
        }

        private void Update()
        {
            if (_player != null && _playerRb != null)
            {
                _animator.SetFloat(SpeedHash, Mathf.Abs(_playerRb.linearVelocity.x));
                _animator.SetBool(IsGroundedHash, _player.IsGrounded);
                _animator.SetBool(IsGrapplingHash, _player.IsGrappling);
                _animator.SetBool(IsHealingHash, _playerAdrenaline != null && _playerAdrenaline.IsHealing);
                if (_hasIsClimbing) _animator.SetBool(IsClimbingHash, _player.IsClimbing);
                if (_hasIsDashing) _animator.SetBool(IsDashingHash, _player.IsDashing);
                if (_hasVelY) _animator.SetFloat(VelYHash, _playerRb.linearVelocity.y);
                if (_hasClimbSpeed) _animator.SetFloat(ClimbSpeedHash, _player.IsClimbing && Mathf.Abs(_player.VerticalInput) > 0.05f ? 1f : 0f);
                UpdateSpriteVisualTint();
            }
            else if (_lumberjack != null)
            {
                _animator.SetFloat(SpeedHash, _lumberjack.IsMoving ? 1f : 0f);
                _animator.SetBool(IsWindingUpHash, _lumberjack.IsWindingUp);
                if (_hasIsDefeated) _animator.SetBool(IsDefeatedHash, _lumberjack.IsDefeated);
                if (_sprite != null && !_lumberjack.IsDefeated)
                {
                    // spr_lumberjack faces left by default; flipX when patrolling right.
                    _sprite.flipX = _lumberjack.PatrolDir > 0;
                }
                UpdateSpriteVisualTint();
            }
        }

        private void HandlePlayerAttack(Vector2 dir)
        {
            if (dir.y > 0.5f) _animator.SetTrigger(AttackUpHash);
            else if (dir.y < -0.5f) _animator.SetTrigger(AttackDownHash);
            else _animator.SetTrigger(AttackHash);
        }

        private void HandleAttack()
        {
            _animator.SetTrigger(AttackHash);
        }

        private void HandleThrow()
        {
            _animator.SetTrigger(_hasThrow ? ThrowHash : AttackHash);
        }

        private void HandleHurt()
        {
            _animator.SetTrigger(HurtHash);
            _hurtFlashTimer = 0.18f;
            if (_player != null) _invincibilityBlinkTimer = 1.15f;
        }

        private void HandleDefeated()
        {
            if (_hasDefeat) _animator.SetTrigger(DefeatHash);
        }

        private void HandleHealed()
        {
            _healGlowTimer = 0.6f;
        }

        private void UpdateSpriteVisualTint()
        {
            if (_hurtFlashTimer > 0f) _hurtFlashTimer -= Time.deltaTime;
            if (_invincibilityBlinkTimer > 0f) _invincibilityBlinkTimer -= Time.deltaTime;
            if (_healGlowTimer > 0f) _healGlowTimer -= Time.deltaTime;

            if (_sprite != null)
            {
                if (_hurtFlashTimer > 0f)
                {
                    float t = Mathf.Clamp01(_hurtFlashTimer / 0.18f);
                    Color hitColor = _lumberjack != null
                        ? new Color(1f, 0.42f, 0.42f, 1f)
                        : new Color(1f, 0.32f, 0.32f, 1f);
                    _sprite.color = Color.Lerp(Color.white, hitColor, t);
                }
                else if (_healGlowTimer > 0f)
                {
                    float t = Mathf.Clamp01(_healGlowTimer / 0.6f);
                    _sprite.color = Color.Lerp(Color.white, new Color(0.55f, 1f, 0.6f, 1f), t * 0.85f);
                }
                else if (_invincibilityBlinkTimer > 0f && _player != null)
                {
                    float alpha = Mathf.Lerp(0.45f, 1f, 0.5f + 0.5f * Mathf.Cos(_invincibilityBlinkTimer * 32f));
                    _sprite.color = new Color(1f, 1f, 1f, alpha);
                }
                else if (_lumberjack != null && _lumberjack.IsWindingUp)
                {
                    _sprite.color = new Color(1f, 0.94f, 0.72f, 1f);
                }
                else
                {
                    _sprite.color = Color.white;
                }
            }

            if (_healGlowSr != null && _sprite != null)
            {
                float t = Mathf.Clamp01(_healGlowTimer / 0.6f);
                _healGlowSr.enabled = _healGlowTimer > 0f;
                if (_healGlowTimer > 0f)
                {
                    _healGlowSr.sprite = _sprite.sprite;
                    _healGlowSr.flipX = _sprite.flipX;
                    _healGlowSr.transform.localScale = _sprite.transform.localScale * (1.14f + (1f - t) * 0.22f);
                    _healGlowSr.color = new Color(0.3f, 1f, 0.45f, t * 0.78f);
                }
            }
        }
    }
}
