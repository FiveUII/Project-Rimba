using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ProjectRimba.Enemy;
using ProjectRimba.Systems;

namespace ProjectRimba.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(DistanceJoint2D))]
    public class OrangutanController : MonoBehaviour
    {
        [Header("Movement (Hollow Knight Feel)")]
        [SerializeField] private float walkSpeed = 7.5f;
        [SerializeField] private float groundAccel = 70f;
        [SerializeField] private float airAccel = 48f;
        [SerializeField] private float jumpVelocity = 15f;
        [SerializeField] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float fallGravityMultiplier = 1.5f;
        [SerializeField] private float maxFallSpeed = 22f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float doubleJumpVelocity = 18.5f;

        [Header("Dash (Left Shift)")]
        [SerializeField] private float dashSpeed = 19f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.6f;

        [Header("Melee & Pogo (Left Click)")]
        [SerializeField] private float attackDamage = 25f;
        [SerializeField] private float attackRange = 1.6f;
        [SerializeField] private float attackRadius = 0.9f;
        [SerializeField] private float attackCooldown = 0.28f;
        [SerializeField] private float pogoVelocity = 14f;
        [SerializeField] private float adrenalinePerHit = 20f;
        [SerializeField] private LayerMask enemyLayers;
        [SerializeField] private LayerMask pogoableLayers;

        [Header("Grapple Swing (Right Click)")]
        [SerializeField] private float grappleRange = 1.85f;
        [SerializeField] private float pythonGrappleMultiplier = 3.9f;
        [SerializeField] private float swingPumpForce = 45f;
        [SerializeField] private float releaseBoost = 1.15f;
        [SerializeField] private float maxSwingSpeed = 16f;
        [SerializeField] private float maxReleaseSpeed = 20f;
        [SerializeField] private LayerMask grabbableLayers;

        [Header("Tree Climbing & Tree Leap")]
        [SerializeField] private float climbSpeed = 5.5f;
        [SerializeField] private float treeLeapHorizontalSpeed = 10.5f;
        [SerializeField] private float treeLeapVerticalSpeed = 13.5f;
        [SerializeField] private float treeClimbCooldown = 0.22f;
        [SerializeField] private Vector2 treeCheckSize = new Vector2(0.8f, 1.4f);

        [Header("Slopes")]
        [SerializeField] private float maxSlopeAngle = 50f;
        [SerializeField] private float slopeCheckDistance = 1.3f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.95f);
        [SerializeField] private float groundCheckRadius = 0.25f;

        [Header("Visuals")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private Vector2 swingHandVisualOffset = new Vector2(1.22f, 3.40f);
        [SerializeField] private LineRenderer grappleLine;
        [SerializeField] private SpriteRenderer slashVisual;
        [SerializeField] private Material pythonGrappleMaterial;
        [SerializeField] private bool startWithPythonUnlocked;
        [SerializeField] private bool startWithHornbillUnlocked;

        public event Action<bool> OnPythonUnlockedChanged;
        public event Action<bool> OnHornbillUnlockedChanged;
        public event Action<Vector2> OnAttack;

        public bool IsGrappling { get; private set; }
        public bool IsClimbing { get; private set; }
        public bool IsDashing => _dashTimer > 0f;
        public float VerticalInput => _verticalInput;
        public bool IsNearGrabbable { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool HasPythonSkill { get; private set; }
        public bool HasHornbillSkill { get; private set; }
        public Collider2D CurrentGrappledCollider { get; private set; }
        public Vector2 LastSafePosition { get; private set; }

        private float EffectiveGrappleRange => HasPythonSkill ? grappleRange * pythonGrappleMultiplier : grappleRange;

        public void UnlockPythonSkill()
        {
            if (HasPythonSkill) return;
            HasPythonSkill = true;
            if (grappleLine != null)
            {
                if (pythonGrappleMaterial != null)
                {
                    grappleLine.sharedMaterial = pythonGrappleMaterial;
                    grappleLine.textureMode = LineTextureMode.Stretch;
                    grappleLine.startColor = Color.white;
                    grappleLine.endColor = Color.white;
                    grappleLine.startWidth = 0.85f;
                    grappleLine.endWidth = 0.85f;
                }
                else
                {
                    grappleLine.startColor = new Color(0.25f, 0.85f, 0.4f, 1f);
                    grappleLine.endColor = new Color(0.25f, 0.85f, 0.4f, 1f);
                }
            }
            OnPythonUnlockedChanged?.Invoke(true);
        }

        public void UnlockHornbillSkill()
        {
            if (HasHornbillSkill) return;
            HasHornbillSkill = true;
            _airJumpAvailable = true;
            OnHornbillUnlockedChanged?.Invoke(true);
        }

        private Rigidbody2D _rb;
        private DistanceJoint2D _grappleJoint;
        private PlayerAdrenaline _adrenaline;
        private Camera _mainCamera;
        private CameraFollow2D _cameraFollow;

        private readonly List<Collider2D> _hitResults = new List<Collider2D>(8);
        private ContactFilter2D _attackFilter;
        private ContactFilter2D _treeFilter;

        private float _moveInput;
        private float _verticalInput;
        private float _pogoWindowUntil;
        private bool _pogoConsumedThisSwing;

        private const float PogoWindowDuration = 0.14f;
        private const float PogoCheckOffsetY = 1.45f;
        private const float PogoCheckRadius = 1.35f;
        private float _facingDir = 1f;
        private float _defaultGravity;
        private int _coyoteTicks;
        private int _jumpBufferTicks;
        private float _dashTimer;
        private float _nextDashTime;
        private float _nextAttackTime;
        private float _slashTimer;
        private float _hitStopEndTime;
        private bool _inHitStop;
        private bool _isDead;
        private Vector2 _mouseWorldPos;
        private Vector2 _grapplePoint;

        public bool IsDead => _isDead;

        public void SetDeadState()
        {
            _isDead = true;
            if (IsGrappling) StopGrapple(false);
            if (IsClimbing) StopClimbing();
            _dashTimer = 0f;
            _rb.gravityScale = _defaultGravity;
            _moveInput = 0f;
            _verticalInput = 0f;
            if (slashVisual != null) slashVisual.enabled = false;
            if (_branchHighlightSr != null) _branchHighlightSr.enabled = false;
        }

        public void ReviveAt(Vector2 pos)
        {
            _isDead = false;
            ResetMovementState();
            _coyoteTicks = 0;
            _jumpBufferTicks = 0;
            _wasGrounded = false;
            _visualSquash = Vector3.one;
            if (visualTransform != null) visualTransform.localScale = Vector3.one;
            _rb.position = pos;
            _rb.linearVelocity = Vector2.zero;
            transform.position = pos;
            LastSafePosition = pos;
        }

        private Vector3 _visualSquash = Vector3.one;
        private bool _wasGrounded;
        private bool _airJumpAvailable;
        private float _grappleMomentumUntil;
        private Texture2D _fallbackHighlightTex;
        private Sprite _fallbackHighlightSprite;
        private SpriteRenderer _branchHighlightSr;
        private ClimbableTree _currentTree;
        private BurningBranch _activeBurningBranch;
        private float _burningBranchHoldTimer;
        private float _climbCooldownUntil;
        private Vector3 _defaultVisualLocalPos;
        private float _shortGrabArmLength = 2.60f;
        private float _handRestAngleDeg = 62.06f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _grappleJoint = GetComponent<DistanceJoint2D>();
            TryGetComponent(out _adrenaline);
            _mainCamera = Camera.main;
            if (_mainCamera != null) _mainCamera.TryGetComponent(out _cameraFollow);

            if (visualTransform == null) visualTransform = transform.Find("Visual");
            if (visualTransform != null)
            {
                _defaultVisualLocalPos = visualTransform.localPosition;
                Vector2 handFromBody = (Vector2)_defaultVisualLocalPos + swingHandVisualOffset;
                _shortGrabArmLength = Mathf.Max(0.8f, handFromBody.magnitude);
                _handRestAngleDeg = Mathf.Atan2(handFromBody.y, handFromBody.x) * Mathf.Rad2Deg;
            }

            if (grappleLine == null) TryGetComponent(out grappleLine);
            if (grappleLine != null) grappleLine.enabled = false;
            if (slashVisual != null) slashVisual.enabled = false;

            _defaultGravity = _rb.gravityScale;
            _grappleJoint.enabled = false;
            _grappleJoint.autoConfigureDistance = false;
            _grappleJoint.maxDistanceOnly = true;

            _attackFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
            _treeFilter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
            LastSafePosition = transform.position;

            var hlGo = new GameObject("BranchHighlight_Visual");
            _branchHighlightSr = hlGo.AddComponent<SpriteRenderer>();
            _branchHighlightSr.enabled = false;
            _fallbackHighlightSprite = CreateDiamondSprite(out _fallbackHighlightTex);
        }

        private void Start()
        {
            if (startWithPythonUnlocked)
            {
                UnlockPythonSkill();
            }
            if (startWithHornbillUnlocked)
            {
                UnlockHornbillSkill();
            }
        }

        private static Sprite CreateDiamondSprite(out Texture2D tex)
        {
            const int s = 12;
            tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs(x - half) + Mathf.Abs(y - half);
                    tex.SetPixel(x, y, d <= half ? Color.white : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private void OnDestroy()
        {
            if (_branchHighlightSr != null) Destroy(_branchHighlightSr.gameObject);
            if (_fallbackHighlightSprite != null) Destroy(_fallbackHighlightSprite);
            if (_fallbackHighlightTex != null) Destroy(_fallbackHighlightTex);
        }

        private void Update()
        {
            if (_inHitStop && Time.unscaledTime >= _hitStopEndTime)
            {
                _inHitStop = false;
                if (Time.timeScale > 0f && !EnemyIntroTutorial.IsSlowMoActive && !_isDead) Time.timeScale = 1f;
            }

            if (_slashTimer > 0f)
            {
                _slashTimer -= Time.deltaTime;
                if (_slashTimer <= 0f && slashVisual != null) slashVisual.enabled = false;
            }

            if (_isDead || Keyboard.current == null || Mouse.current == null) return;
            if (Time.timeScale <= 0.001f || TutorialZone.IsModalBlockingInput)
            {
                _moveInput = 0f;
                _verticalInput = 0f;
                return;
            }

            if (_mainCamera != null)
            {
                Vector2 screenPos = Mouse.current.position.ReadValue();
                float camDepth = Mathf.Abs(_mainCamera.transform.position.z);
                _mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, camDepth));
            }

            float input = 0f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input += 1f;
            _moveInput = input;

            float vert = 0f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vert += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vert -= 1f;
            _verticalInput = vert;

            if (Mathf.Abs(_moveInput) > 0.01f)
            {
                _facingDir = Mathf.Sign(_moveInput);
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * _facingDir;
                transform.localScale = scale;
            }

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                _jumpBufferTicks = SecondsToTicks(jumpBufferTime);
            }

            if (Keyboard.current.spaceKey.wasReleasedThisFrame && _rb.linearVelocity.y > 0f && !IsGrappling && !IsClimbing)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * jumpCutMultiplier);
            }

            if (Keyboard.current.leftShiftKey.wasPressedThisFrame && IsGrounded && !IsClimbing && !IsGrappling && Time.time >= _nextDashTime && _dashTimer <= 0f)
            {
                StartDash();
            }

            if (Mouse.current.leftButton.wasPressedThisFrame && Time.time >= _nextAttackTime)
            {
                PerformAttack();
            }

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                TryStartGrapple();
            }
            else if (Mouse.current.rightButton.wasReleasedThisFrame && IsGrappling)
            {
                StopGrapple(true);
            }

            IsNearGrabbable = !IsGrappling && FindBestBranch() != null;
        }

        private int SecondsToTicks(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds / Time.fixedDeltaTime));

        private void FixedUpdate()
        {
            if (_isDead)
            {
                _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 12f * Time.fixedDeltaTime), _rb.linearVelocity.y);
                return;
            }

            float prevVelY = _rb.linearVelocity.y;
            IsGrounded = Physics2D.OverlapCircle(_rb.position + groundCheckOffset, groundCheckRadius, groundLayers) != null;
            if (IsGrounded && !_wasGrounded && prevVelY <= -5f)
            {
                _visualSquash = new Vector3(1.22f, 0.80f, 1f);
                GameJuice.Play(SfxId.Land, Mathf.Clamp(Mathf.Abs(prevVelY) / 26f, 0.28f, 0.68f), 0.08f);
                GameJuice.Burst(_rb.position + groundCheckOffset, new Color(0.58f, 0.45f, 0.30f, 0.85f), 6, 3.2f, 0.13f);
            }
            _wasGrounded = IsGrounded;
            if (IsGrounded) _airJumpAvailable = true;
            if (IsGrounded && !IsClimbing) _coyoteTicks = SecondsToTicks(coyoteTime);
            else if (_coyoteTicks > 0) _coyoteTicks--;

            if (!IsGrounded && !_pogoConsumedThisSwing && Time.time <= _pogoWindowUntil)
            {
                CheckActivePogoWindow();
            }

            int bufferTicksThisStep = _jumpBufferTicks;
            if (_jumpBufferTicks > 0) _jumpBufferTicks--;

            if (_dashTimer > 0f)
            {
                if (bufferTicksThisStep > 0 && _coyoteTicks > 0)
                {
                    _dashTimer = 0f;
                }
                else
                {
                    _dashTimer -= Time.fixedDeltaTime;
                    float fallY = _rb.linearVelocity.y;
                    if (!IsGrounded && fallY < -1.5f)
                    {
                        _dashTimer = 0f;
                        _rb.gravityScale = _defaultGravity * fallGravityMultiplier;
                    }
                    else
                    {
                        _rb.gravityScale = (!IsGrounded && fallY < 0f) ? _defaultGravity * fallGravityMultiplier : _defaultGravity;
                        _rb.linearVelocity = new Vector2(_facingDir * dashSpeed, Mathf.Max(fallY, -maxFallSpeed));
                    }
                    if (_dashTimer <= 0f)
                    {
                        _rb.gravityScale = (!IsGrounded && _rb.linearVelocity.y < 0f) ? _defaultGravity * fallGravityMultiplier : _defaultGravity;
                    }
                    return;
                }
            }

            if (IsGrappling)
            {
                _airJumpAvailable = true;
                _rb.gravityScale = 3.0f;
                int wallMask = groundLayers.value & ~grabbableLayers.value;
                if (Physics2D.Linecast(_rb.position, _grapplePoint, wallMask))
                {
                    StopGrapple(false);
                    return;
                }

                if (Mathf.Abs(_moveInput) > 0.01f)
                {
                    Vector2 toAnchor = (_grapplePoint - _rb.position).normalized;
                    Vector2 tangent = new Vector2(toAnchor.y, -toAnchor.x);
                    if (tangent.x < 0f) tangent = -tangent;
                    _rb.AddForce(tangent * (_moveInput * swingPumpForce));
                }
                _rb.linearVelocity = Vector2.ClampMagnitude(_rb.linearVelocity, maxSwingSpeed);
                if (_activeBurningBranch != null)
                {
                    _burningBranchHoldTimer += Time.fixedDeltaTime;
                    float ratio = Mathf.Clamp01(_burningBranchHoldTimer / Mathf.Max(0.2f, _activeBurningBranch.MaxHoldDuration));
                    _activeBurningBranch.SetHoldProgress(ratio);
                    if (_burningBranchHoldTimer >= _activeBurningBranch.MaxHoldDuration)
                    {
                        var burned = _activeBurningBranch;
                        burned.TriggerOverheatBurst();
                        StopGrapple(false);
                        if (TryGetComponent(out PlayerHealth ph))
                        {
                            ph.TakeDamage(1f, Vector2.down);
                            ph.ApplyBurn();
                        }
                    }
                }
                return;
            }

            if (IsClimbing)
            {
                _airJumpAvailable = true;
                if (_currentTree == null)
                {
                    StopClimbing();
                }
                else
                {
                    if (bufferTicksThisStep > 0)
                    {
                        float leapX = Mathf.Abs(_moveInput) > 0.05f ? _moveInput * treeLeapHorizontalSpeed : 0f;
                        float leapY = Mathf.Abs(_moveInput) > 0.05f ? treeLeapVerticalSpeed : treeLeapVerticalSpeed * 0.85f;
                        StopClimbing();
                        _climbCooldownUntil = Time.time + treeClimbCooldown;
                        _rb.linearVelocity = new Vector2(leapX, leapY);
                        _jumpBufferTicks = 0;
                        _coyoteTicks = 0;
                        return;
                    }

                    if (IsGrounded && _verticalInput < -0.1f)
                    {
                        StopClimbing();
                    }
                    else
                    {
                        Bounds b = _currentTree.ClimbBounds;
                        if (_rb.position.y >= b.max.y - 0.55f && _currentTree.AutoMantleDir != 0 && _verticalInput > 0.1f)
                        {
                            int dir = _currentTree.AutoMantleDir > 0 ? 1 : -1;
                            StopClimbing();
                            _climbCooldownUntil = Time.time + treeClimbCooldown;
                            _rb.linearVelocity = new Vector2(dir * walkSpeed * 0.85f, jumpVelocity * 0.62f);
                            return;
                        }
                        if (_rb.position.y >= b.max.y - 0.6f && Mathf.Abs(_moveInput) > 0.1f && _verticalInput >= 0f)
                        {
                            StopClimbing();
                            _climbCooldownUntil = Time.time + treeClimbCooldown;
                            _rb.linearVelocity = new Vector2(_moveInput * walkSpeed, jumpVelocity * 0.62f);
                            return;
                        }
                        float targetX = Mathf.MoveTowards(_rb.position.x, _currentTree.TrunkCenterX, 14f * Time.fixedDeltaTime);
                        float clampedY = Mathf.Clamp(_rb.position.y + _verticalInput * climbSpeed * Time.fixedDeltaTime, b.min.y + 0.5f, b.max.y - 0.3f);
                        _rb.MovePosition(new Vector2(targetX, clampedY));
                        _rb.linearVelocity = Vector2.zero;
                        return;
                    }
                }
            }
            else if (Mathf.Abs(_verticalInput) > 0.1f && Time.time >= _climbCooldownUntil)
            {
                TryStartClimbing();
                if (IsClimbing) return;
            }

            RaycastHit2D slopeHit = Physics2D.Raycast(_rb.position, Vector2.down, slopeCheckDistance, groundLayers);
            float slopeAngle = slopeHit.collider != null ? Vector2.Angle(slopeHit.normal, Vector2.up) : 0f;
            bool onWalkableSlope = IsGrounded && slopeHit.collider != null && slopeAngle > 1f && slopeAngle <= maxSlopeAngle;

            if (IsGrounded && slopeHit.collider != null && slopeAngle < 10f && !slopeHit.collider.TryGetComponent<Hazard>(out _))
            {
                LastSafePosition = _rb.position;
            }

            Vector2 vel = _rb.linearVelocity;
            float accel = IsGrounded ? groundAccel : airAccel;

            if (bufferTicksThisStep > 0 && _coyoteTicks > 0)
            {
                _rb.gravityScale = _defaultGravity;
                vel.x = Mathf.MoveTowards(vel.x, _moveInput * walkSpeed, accel * Time.fixedDeltaTime);
                vel.y = jumpVelocity;
                _jumpBufferTicks = 0;
                _coyoteTicks = 0;
                _rb.linearVelocity = vel;
                _visualSquash = new Vector3(0.82f, 1.22f, 1f);
                GameJuice.Play(SfxId.Jump, 0.52f);
                GameJuice.Burst(_rb.position + groundCheckOffset, new Color(0.66f, 0.56f, 0.38f, 0.8f), 6, 3.4f, 0.13f);
                return;
            }

            if (bufferTicksThisStep > 0 && HasHornbillSkill && _airJumpAvailable && !IsGrounded)
            {
                _airJumpAvailable = false;
                _jumpBufferTicks = 0;
                _rb.gravityScale = _defaultGravity;
                vel.x = Mathf.MoveTowards(vel.x, _moveInput * walkSpeed, airAccel * Time.fixedDeltaTime);
                vel.y = doubleJumpVelocity;
                _rb.linearVelocity = vel;
                _visualSquash = new Vector3(0.80f, 1.24f, 1f);
                GameJuice.Play(SfxId.Jump, 0.58f, 0.12f);
                GameJuice.Play(SfxId.Chime, 0.35f, 0.08f);
                GameJuice.Burst(_rb.position + groundCheckOffset, new Color(1f, 0.847f, 0.459f, 0.95f), 10, 4.8f, 0.16f);
                return;
            }

            if (onWalkableSlope && Mathf.Abs(_moveInput) < 0.01f)
            {
                _rb.gravityScale = 0f;
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            _rb.gravityScale = (!IsGrounded && vel.y < 0f) ? _defaultGravity * fallGravityMultiplier : _defaultGravity;
            if (onWalkableSlope)
            {
                Vector2 tangent = new Vector2(slopeHit.normal.y, -slopeHit.normal.x).normalized;
                float targetSpeed = Mathf.MoveTowards(vel.magnitude * Mathf.Sign(vel.x == 0f ? _moveInput : vel.x), _moveInput * walkSpeed, accel * Time.fixedDeltaTime);
                Vector2 projected = tangent * targetSpeed;
                _rb.linearVelocity = new Vector2(projected.x, Mathf.Min(projected.y, jumpVelocity * 0.6f));
            }
            else
            {
                vel.x = Mathf.MoveTowards(vel.x, _moveInput * walkSpeed, accel * Time.fixedDeltaTime);
                if (!IsGrounded && vel.y < -maxFallSpeed) vel.y = -maxFallSpeed;
                _rb.linearVelocity = vel;
            }
        }

        private void LateUpdate()
        {
            UpdateBranchHighlight();
            UpdateGrappleVisuals();
            if (visualTransform != null)
            {
                _visualSquash = Vector3.Lerp(_visualSquash, Vector3.one, Mathf.Clamp01(16f * Time.deltaTime));
                visualTransform.localScale = _visualSquash;
            }
        }

        private void UpdateGrappleVisuals()
        {
            if (IsGrappling && visualTransform != null)
            {
                Vector2 toAnchor = _grapplePoint - _rb.position;
                if (toAnchor.sqrMagnitude > 0.0001f)
                {
                    Vector2 dir = toAnchor.normalized;
                    float facing = Mathf.Sign(transform.localScale.x);
                    float desiredLocalAngle = Mathf.Atan2(dir.y, dir.x * facing) * Mathf.Rad2Deg;
                    float theta = Mathf.DeltaAngle(_handRestAngleDeg, desiredLocalAngle);
                    Quaternion rot = Quaternion.Euler(0f, 0f, theta);
                    visualTransform.localRotation = rot;
                    visualTransform.localPosition = rot * _defaultVisualLocalPos;

                    if (!HasPythonSkill)
                    {
                        Vector3 handWorld = visualTransform.TransformPoint(swingHandVisualOffset);
                        Vector3 err = (Vector3)_grapplePoint - handWorld;
                        visualTransform.position += Vector3.ClampMagnitude(err, 0.35f);
                    }
                }
            }
            else if (visualTransform != null)
            {
                visualTransform.localRotation = Quaternion.identity;
                visualTransform.localPosition = _defaultVisualLocalPos;
            }

            if (grappleLine == null) return;

            bool showPythonLine = IsGrappling && HasPythonSkill;
            grappleLine.enabled = showPythonLine;
            if (showPythonLine)
            {
                Vector3 handWorld = visualTransform != null
                    ? visualTransform.TransformPoint(swingHandVisualOffset)
                    : (Vector3)(_rb.position + new Vector2(_facingDir * 0.35f, 0.15f));
                grappleLine.SetPosition(0, handWorld);
                grappleLine.SetPosition(1, _grapplePoint);
            }
        }

        private void UpdateBranchHighlight()
        {
            if (_branchHighlightSr == null) return;

            Collider2D target = IsGrappling ? CurrentGrappledCollider : FindBestBranch();
            Color col = IsGrappling ? new Color(0.4f, 1f, 0.5f, 0.9f) : new Color(0.85f, 1f, 0.35f, 0.85f);
            if (target != null && target.TryGetComponent(out SpriteRenderer targetSr) && targetSr.sprite != null)
            {
                _branchHighlightSr.enabled = true;
                _branchHighlightSr.sprite = targetSr.sprite;
                _branchHighlightSr.flipX = targetSr.flipX;
                _branchHighlightSr.sortingOrder = targetSr.sortingOrder - 1;
                _branchHighlightSr.transform.SetPositionAndRotation(targetSr.transform.position, targetSr.transform.rotation);
                float pulse = 1.12f + 0.04f * Mathf.Sin(Time.time * 8f);
                _branchHighlightSr.transform.localScale = targetSr.transform.lossyScale * pulse;
                _branchHighlightSr.color = col;
            }
            else if (target != null && _fallbackHighlightSprite != null)
            {
                _branchHighlightSr.enabled = true;
                _branchHighlightSr.sprite = _fallbackHighlightSprite;
                _branchHighlightSr.flipX = false;
                _branchHighlightSr.sortingOrder = 8;
                _branchHighlightSr.transform.SetPositionAndRotation(target.transform.position, Quaternion.identity);
                float pulse = 0.72f + 0.14f * Mathf.Sin(Time.time * 8f);
                _branchHighlightSr.transform.localScale = new Vector3(pulse, pulse, 1f);
                _branchHighlightSr.color = col;
            }
            else
            {
                _branchHighlightSr.enabled = false;
            }
        }

        private void StartDash()
        {
            if (IsGrappling) StopGrapple(false);
            if (IsClimbing) StopClimbing();

            _dashTimer = dashDuration;
            _nextDashTime = Time.time + dashCooldown;
            _rb.gravityScale = _defaultGravity;
            _rb.linearVelocity = new Vector2(_facingDir * dashSpeed, _rb.linearVelocity.y);
            _visualSquash = new Vector3(1.26f, 0.78f, 1f);
            GameJuice.Play(SfxId.Charge, 0.65f);
            GameJuice.Burst(_rb.position + groundCheckOffset, new Color(0.75f, 0.58f, 0.35f, 0.9f), 8, 4.5f, 0.14f);
        }

        public bool TryConsumePogoFromHazard(Vector3 hazardPos)
        {
            if (IsGrounded || _pogoConsumedThisSwing || Time.time > _pogoWindowUntil) return false;
            TriggerPogoBounce(hazardPos, triggerFeedback: true);
            return true;
        }

        private bool HasPogoTargetBelow()
        {
            _attackFilter.layerMask = enemyLayers | pogoableLayers;
            Vector2 checkOrigin = _rb.position + Vector2.down * PogoCheckOffsetY;
            int count = Physics2D.OverlapCircle(checkOrigin, PogoCheckRadius, _attackFilter, _hitResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;
                int layerBit = 1 << col.gameObject.layer;
                if (col.TryGetComponent(out Hazard hz) && hz.AllowPogo) return true;
                if ((enemyLayers.value & layerBit) != 0 && col.TryGetComponent(out IDamageable _))
                {
                    if (col.TryGetComponent(out AxeLumberjack logger) && logger.IsDefeated) continue;
                    return true;
                }
            }
            return false;
        }

        private bool HasLivingEnemyInFront(float dirX)
        {
            _attackFilter.layerMask = enemyLayers;
            Vector2 checkOrigin = _rb.position + Vector2.right * (dirX * attackRange);
            int count = Physics2D.OverlapCircle(checkOrigin, attackRadius, _attackFilter, _hitResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;
                if (col.TryGetComponent(out AxeLumberjack logger) && logger.IsDefeated) continue;
                if (col.TryGetComponent(out IDamageable _)) return true;
            }
            return false;
        }

        private void CheckActivePogoWindow()
        {
            Vector2 hitOrigin = _rb.position + Vector2.down * PogoCheckOffsetY;
            _attackFilter.layerMask = enemyLayers | pogoableLayers;
            int count = Physics2D.OverlapCircle(hitOrigin, PogoCheckRadius, _attackFilter, _hitResults);
            bool hitEnemy = false;
            bool hitLivingLogger = false;
            bool pogoTriggered = false;
            bool momentumStrike = IsGrappling || (!IsGrounded && Time.time <= _grappleMomentumUntil);
            float dmg = momentumStrike ? attackDamage * 2f : attackDamage;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;
                int layerBit = 1 << col.gameObject.layer;
                if ((enemyLayers.value & layerBit) != 0 && col.TryGetComponent(out IDamageable target))
                {
                    if (col.TryGetComponent(out AxeLumberjack logger) && !logger.IsDefeated)
                    {
                        hitLivingLogger = true;
                    }
                    target.TakeDamage(dmg, Vector2.up);
                    hitEnemy = true;
                    pogoTriggered = true;
                }
                else if (col.TryGetComponent(out Hazard hz) && hz.AllowPogo)
                {
                    pogoTriggered = true;
                }
            }

            if (hitEnemy) ApplyAttackHitFeedback(hitOrigin, hitLivingLogger, momentumStrike);
            if (pogoTriggered) TriggerPogoBounce(hitOrigin, !hitEnemy);
        }

        private void PerformAttack()
        {
            _nextAttackTime = Time.time + attackCooldown;

            Vector2 toMouse = _mouseWorldPos - _rb.position;
            Vector2 attackDir;
            if (_verticalInput < -0.5f && !IsGrounded)
            {
                attackDir = Vector2.down;
            }
            else if (_verticalInput > 0.5f)
            {
                attackDir = Vector2.up;
            }
            else if (!IsGrounded && toMouse.y < -0.35f && toMouse.y < -Mathf.Abs(toMouse.x) * 0.45f)
            {
                attackDir = Vector2.down;
            }
            else if (!IsGrounded && _rb.linearVelocity.y <= 2.5f && HasPogoTargetBelow()
                && !HasLivingEnemyInFront(toMouse.x >= 0f ? 1f : -1f))
            {
                attackDir = Vector2.down;
            }
            else if (Mathf.Abs(toMouse.y) > Mathf.Abs(toMouse.x))
            {
                attackDir = toMouse.y >= 0f ? Vector2.up : Vector2.down;
            }
            else
            {
                attackDir = toMouse.x >= 0f ? Vector2.right : Vector2.left;
                _facingDir = attackDir.x;
                transform.localScale = new Vector3(_facingDir, 1f, 1f);
            }

            OnAttack?.Invoke(attackDir);
            GameJuice.Play(SfxId.Swing, 0.45f);

            bool isDownPogoSwing = attackDir == Vector2.down && !IsGrounded;
            if (isDownPogoSwing)
            {
                _pogoWindowUntil = Time.time + PogoWindowDuration;
                _pogoConsumedThisSwing = false;
            }

            Vector2 hitOrigin = isDownPogoSwing ? _rb.position + Vector2.down * PogoCheckOffsetY : _rb.position + attackDir * attackRange;
            float hitRadius = isDownPogoSwing ? PogoCheckRadius : attackRadius;
            ShowSlashVisual(hitOrigin, attackDir);

            _attackFilter.layerMask = enemyLayers | pogoableLayers;
            int count = Physics2D.OverlapCircle(hitOrigin, hitRadius, _attackFilter, _hitResults);
            bool hitEnemy = false;
            bool hitLivingLogger = false;
            bool pogoTriggered = false;
            bool momentumStrike = IsGrappling || (!IsGrounded && Time.time <= _grappleMomentumUntil);
            float dmg = momentumStrike ? attackDamage * 2f : attackDamage;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;

                int layerBit = 1 << col.gameObject.layer;
                if ((enemyLayers.value & layerBit) != 0 && col.TryGetComponent(out IDamageable target))
                {
                    if (col.TryGetComponent(out AxeLumberjack logger) && !logger.IsDefeated)
                    {
                        hitLivingLogger = true;
                    }
                    target.TakeDamage(dmg, -attackDir);
                    hitEnemy = true;
                }

                if (isDownPogoSwing && ((enemyLayers.value & layerBit) != 0 || (col.TryGetComponent(out Hazard hz) && hz.AllowPogo)))
                {
                    pogoTriggered = true;
                }
            }

            if (hitEnemy) ApplyAttackHitFeedback(hitOrigin, hitLivingLogger, momentumStrike);
            if (pogoTriggered) TriggerPogoBounce(hitOrigin, !hitEnemy);
        }

        private void ApplyAttackHitFeedback(Vector2 hitOrigin, bool hitLivingLogger, bool momentumStrike)
        {
            if (_adrenaline != null) _adrenaline.AddAdrenaline(adrenalinePerHit);
            if (hitLivingLogger && momentumStrike)
            {
                _grappleMomentumUntil = 0f;
                TriggerFeedback(0.28f, 0.16f, 0.075f);
                GameJuice.Play(SfxId.KoBoom, 0.7f);
                GameJuice.Burst(hitOrigin, new Color(1f, 0.65f, 0.2f, 1f), 16, 7f, 0.18f);
                StyleTracker.RecordStyle("MOMENTUM STRIKE!", 200, "momentum");
            }
            else
            {
                TriggerFeedback(0.18f, 0.1f, 0.04f);
                GameJuice.Play(SfxId.Hit, 0.72f);
                GameJuice.Burst(hitOrigin, new Color(1f, 0.85f, 0.35f, 1f), 9, 5.5f, 0.15f);
            }
        }

        private void TriggerPogoBounce(Vector3 fxPos, bool triggerFeedback)
        {
            _pogoConsumedThisSwing = true;
            _airJumpAvailable = true;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, pogoVelocity);
            _visualSquash = new Vector3(0.80f, 1.26f, 1f);
            GameJuice.Play(SfxId.Pogo, 0.72f);
            GameJuice.Burst(fxPos, new Color(0.65f, 1f, 0.45f, 1f), 10, 6f, 0.15f);
            if (triggerFeedback) TriggerFeedback(0.12f, 0.07f, 0.02f);
        }

        private void ShowSlashVisual(Vector2 origin, Vector2 dir)
        {
            if (slashVisual == null) return;
            slashVisual.transform.position = origin;
            Vector3 s = slashVisual.transform.localScale;
            slashVisual.transform.localScale = new Vector3(Mathf.Abs(s.x) * _facingDir, Mathf.Abs(s.y), s.z);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            slashVisual.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            slashVisual.flipY = dir.x < -0.5f;
            slashVisual.enabled = true;
            _slashTimer = 0.09f;
        }

        private Collider2D FindBestBranch()
        {
            _attackFilter.layerMask = grabbableLayers;
            int count = Physics2D.OverlapCircle(_rb.position, EffectiveGrappleRange, _attackFilter, _hitResults);
            int wallMask = groundLayers.value & ~grabbableLayers.value;
            Collider2D best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;
                if (Physics2D.Linecast(_rb.position, col.transform.position, wallMask)) continue;

                float distToMouse = Vector2.Distance(col.transform.position, _mouseWorldPos);
                if (distToMouse < bestScore)
                {
                    bestScore = distToMouse;
                    best = col;
                }
            }
            return best;
        }

        private void TryStartGrapple()
        {
            Collider2D branch = FindBestBranch();
            if (branch == null) return;

            if (IsClimbing) StopClimbing();
            if (_dashTimer > 0f)
            {
                _dashTimer = 0f;
                _rb.gravityScale = _defaultGravity;
            }

            IsGrappling = true;
            CurrentGrappledCollider = branch;
            _activeBurningBranch = branch.GetComponent<BurningBranch>();
            _burningBranchHoldTimer = 0f;
            _grapplePoint = branch.transform.position;
            _grappleJoint.connectedAnchor = _grapplePoint;
            if (HasPythonSkill)
            {
                _grappleJoint.maxDistanceOnly = true;
                _grappleJoint.distance = Mathf.Clamp(Vector2.Distance(_rb.position, _grapplePoint), _shortGrabArmLength, EffectiveGrappleRange);
            }
            else
            {
                _grappleJoint.maxDistanceOnly = false;
                _grappleJoint.distance = _shortGrabArmLength;
            }
            _grappleJoint.enabled = true;
            _visualSquash = new Vector3(0.85f, 1.18f, 1f);
            GameJuice.Play(SfxId.Grapple, 0.6f);
            GameJuice.Burst(_grapplePoint, new Color(0.55f, 0.95f, 0.45f, 1f), 7, 4f, 0.14f);
        }

        private void TryStartClimbing()
        {
            int count = Physics2D.OverlapBox(_rb.position, treeCheckSize, 0f, _treeFilter, _hitResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col != null && col.TryGetComponent(out ClimbableTree tree))
                {
                    if (IsGrounded && _verticalInput < -0.1f) return;
                    if (tree.AutoMantleDir != 0 && IsGrounded && _rb.position.y >= tree.ClimbBounds.max.y - 0.85f) continue;
                    IsClimbing = true;
                    _currentTree = tree;
                    _rb.gravityScale = 0f;
                    _rb.linearVelocity = Vector2.zero;
                    return;
                }
            }
        }

        private void StopClimbing()
        {
            IsClimbing = false;
            _currentTree = null;
            _rb.gravityScale = _defaultGravity;
        }

        public void ResetMovementState()
        {
            ForceStopGrapple();
            if (IsClimbing) StopClimbing();
            _dashTimer = 0f;
            _rb.gravityScale = _defaultGravity;
        }

        public void ForceStopGrapple()
        {
            if (IsGrappling) StopGrapple(false);
        }

        private void StopGrapple(bool applyBoost)
        {
            IsGrappling = false;
            CurrentGrappledCollider = null;
            if (_activeBurningBranch != null)
            {
                _activeBurningBranch.SetHoldProgress(0f);
                _activeBurningBranch = null;
            }
            _burningBranchHoldTimer = 0f;
            _grappleJoint.enabled = false;

            if (applyBoost && _rb.linearVelocity.sqrMagnitude > 4f)
            {
                if (_rb.linearVelocity.magnitude >= 11.5f)
                {
                    _grappleMomentumUntil = Time.time + 1.15f;
                }
                Vector2 boosted = _rb.linearVelocity * releaseBoost;
                boosted.y += 2f;
                _rb.linearVelocity = Vector2.ClampMagnitude(boosted, maxReleaseSpeed);
            }
        }

        private void TriggerFeedback(float shakeIntensity, float shakeDuration, float freezeDuration)
        {
            if (_cameraFollow != null) _cameraFollow.Shake(shakeIntensity, shakeDuration);

            if (freezeDuration > 0f && Time.timeScale > 0.1f)
            {
                _inHitStop = true;
                _hitStopEndTime = Time.unscaledTime + freezeDuration;
                Time.timeScale = 0.05f;
            }
        }
    }
}
