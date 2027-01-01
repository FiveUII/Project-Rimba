using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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

        [Header("Melee, Combo & Pogo (Left Click / Q)")]
        [SerializeField] private float attackDamage = 25f;
        [SerializeField] private float comboHit1Damage = 20f;
        [SerializeField] private float comboHit2Damage = 25f;
        [SerializeField] private float comboHit3Damage = 40f;
        [SerializeField] private float comboResetWindow = 0.72f;
        [SerializeField] private float comboQuickCooldown = 0.24f;
        [SerializeField] private float comboFinisherCooldown = 0.36f;
        [SerializeField] private float dashStrikeDamage = 35f;
        [SerializeField] private float dashStrikeIFrames = 0.22f;
        [SerializeField] private float roarAdrenalineCost = 40f;
        [SerializeField] private float roarRadius = 5.2f;
        [SerializeField] private float roarDamage = 45f;
        [SerializeField] private float roarCooldown = 1.15f;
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
        [SerializeField] private float pythonCombatRange = 9.0f;
        [SerializeField] private float pythonCombatCooldown = 2.0f;
        [SerializeField] private float pythonZipSpeed = 26f;
        [SerializeField] private float pythonSlamWindow = 0.85f;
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
            _airDashAvailable = true;
            OnHornbillUnlockedChanged?.Invoke(true);
        }

        public void RefreshAirJump()
        {
            _airJumpAvailable = true;
            _airDashAvailable = true;
        }

        public void NotifyParrySuccess(float hitStopDuration = 0.055f)
        {
            _nextDashTime = 0f;
            _nextPythonCombatTime = 0f;
            _airDashAvailable = true;
            _airJumpAvailable = true;
            if (TryGetComponent(out PlayerHealth ph)) ph.GrantBriefInvincibility(0.18f);
            TriggerFeedback(0.22f, 0.12f, hitStopDuration);
        }

        public void TriggerExternalHitStop(float freezeDuration)
        {
            TriggerFeedback(0f, 0f, freezeDuration);
        }

        private const float HealWalkSpeedMultiplier = 0.38f;
        private bool IsHealingActive => _adrenaline != null && _adrenaline.IsHealing;
        public bool IsNetSnared => _netSnareTimer > 0f;
        private float _netSnareTimer;
        private SpriteRenderer _netOverlaySr;
        private float _netOverlayShakePhase;

        public void ApplyNetSnare(float duration)
        {
            if (_isDead || IsDashing || duration <= 0f) return;
            if (IsGrappling) StopGrapple(false);
            if (IsClimbing) StopClimbing();
            _dashTimer = 0f;
            _isAirDashing = false;
            _attackBufferUntil = 0f;
            _netSnareTimer = Mathf.Max(_netSnareTimer, duration);
            EnsureNetOverlay();
            if (_netOverlaySr != null)
            {
                _netOverlaySr.enabled = true;
                _netOverlaySr.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            }
            if (_rb != null) _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.25f, _rb.linearVelocity.y);
            GameJuice.Play(SfxId.OuGrapple, 0.80f, 0.05f);
            GameJuice.Burst(transform.position + Vector3.up * 0.35f, new Color(0.85f, 0.72f, 0.48f, 1f), 10, 4.8f, 0.16f);
        }

        private void EnsureNetOverlay()
        {
            if (_netOverlaySr != null) return;
            Sprite sp = Resources.Load<Sprite>("Sprites/orangutan_net_overlay");
            var go = new GameObject("NetSnareOverlay");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            _netOverlaySr = go.AddComponent<SpriteRenderer>();
            _netOverlaySr.sprite = sp;
            _netOverlaySr.sortingOrder = 16;
            _netOverlaySr.enabled = false;
        }

        private void ClearNetSnare(bool rippedEarly)
        {
            _netSnareTimer = 0f;
            if (_netOverlaySr != null) _netOverlaySr.enabled = false;
            if (rippedEarly)
            {
                GameJuice.Play(SfxId.EnvWoodBreak, 0.55f, 0.04f);
                GameJuice.Burst(transform.position + Vector3.up * 0.4f, new Color(0.85f, 0.72f, 0.48f, 1f), 12, 5.8f, 0.16f);
                StyleTracker.RecordStyle("ROBEK JARING!", 100, "escape", transform.position + Vector3.up * 1.4f);
            }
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

        private const float PogoWindowDuration = 0.18f;
        private const float PogoCheckOffsetY = 1.45f;
        private const float PogoCheckRadius = 1.55f;
        private float _facingDir = 1f;
        private float _defaultGravity;
        private int _coyoteTicks;
        private int _jumpBufferTicks;
        private const float AttackBufferTime = 0.12f;
        private float _attackBufferUntil;
        private float _dashTimer;
        private bool _airDashAvailable;
        private bool _isAirDashing;
        private float _nextDashTime;
        private float _nextAttackTime;
        private int _comboStep;
        private float _comboResetTime;
        private float _dashStrikeWindowUntil;
        private float _nextRoarTime;
        private bool _wasRoarReady;
        private float _stepSfxTimer;
        private float _climbSfxTimer;
        private Vector3 _defaultSlashScale = Vector3.one;
        private float _slashTimer;
        private float _hitStopEndTime;
        private bool _inHitStop;
        private bool _isDead;
        private bool _isInCutscene;
        private float _cutsceneMoveDir;
        private float _cutsceneWalkSpeed;
        private Vector2 _mouseWorldPos;
        private Vector2 _grapplePoint;
        private float _nextPythonCombatTime;
        private float _pythonSlamReadyUntil;
        private float _pythonVfxTimer;
        private Transform _pythonVfxTarget;
        private Vector2 _pythonVfxTargetOffset;
        private Vector2 _pythonVfxFallbackEnd;
        private float _pythonZipTimer;
        private Transform _pythonZipTarget;
        private IPythonTarget _pythonZipTargetInterface;
        private Vector2 _pythonZipAnchorOffset;

        public bool IsDead => _isDead;

        public void StartAutoWalk(float dir, float speed)
        {
            ResetMovementState();
            _attackBufferUntil = 0f;
            _isAirDashing = false;
            _isInCutscene = true;
            _cutsceneMoveDir = Mathf.Sign(dir == 0f ? 1f : dir);
            _cutsceneWalkSpeed = speed;
            _moveInput = 0f;
            _verticalInput = 0f;
            _facingDir = _cutsceneMoveDir;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * _facingDir;
            transform.localScale = scale;
            if (slashVisual != null) slashVisual.enabled = false;
            if (_branchHighlightSr != null) _branchHighlightSr.enabled = false;
            if (_grapplePreviewLine != null) _grapplePreviewLine.enabled = false;
            if (_worldPromptSr != null) _worldPromptSr.enabled = false;
        }

        public void StopAutoWalk()
        {
            _isInCutscene = false;
            _cutsceneMoveDir = 0f;
            if (_rb != null) _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        }

        public void SetDeadState()
        {
            _isDead = true;
            ClearNetSnare(false);
            if (IsGrappling) StopGrapple(false);
            if (IsClimbing) StopClimbing();
            _dashTimer = 0f;
            _isAirDashing = false;
            _attackBufferUntil = 0f;
            _pythonZipTimer = 0f;
            _pythonZipTarget = null;
            _pythonZipTargetInterface = null;
            _pythonVfxTimer = 0f;
            _pythonVfxTarget = null;
            _pythonSlamReadyUntil = 0f;
            _rb.gravityScale = _defaultGravity;
            _moveInput = 0f;
            _verticalInput = 0f;
            if (slashVisual != null) slashVisual.enabled = false;
            if (_branchHighlightSr != null) _branchHighlightSr.enabled = false;
            if (_grapplePreviewLine != null) _grapplePreviewLine.enabled = false;
            if (_worldPromptSr != null) _worldPromptSr.enabled = false;
        }

        public void ReviveAt(Vector2 pos)
        {
            _isDead = false;
            ClearNetSnare(false);
            ResetMovementState();
            _coyoteTicks = 0;
            _jumpBufferTicks = 0;
            _wasGrounded = false;
            _attackBufferUntil = 0f;
            _isAirDashing = false;
            _airDashAvailable = true;
            _pythonZipTimer = 0f;
            _pythonZipTarget = null;
            _pythonZipTargetInterface = null;
            _pythonVfxTimer = 0f;
            _pythonVfxTarget = null;
            _pythonSlamReadyUntil = 0f;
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
        private LineRenderer _grapplePreviewLine;
        private SpriteRenderer _worldPromptSr;
        private Sprite _mouseLeftPromptSprite;
        private Sprite _mouseRightPromptSprite;
        private Sprite _keyWPromptSprite;
        private bool _hasGrapplePreviewTarget;
        private Vector2 _grapplePreviewTargetPos;
        private Color _grapplePreviewColor;
        private ClimbableTree _currentTree;
        private BurningBranch _activeBurningBranch;
        private float _burningBranchHoldTimer;
        private float _climbCooldownUntil;
        private Vector3 _defaultVisualLocalPos;
        private float _shortGrabArmLength = 2.60f;
        private float _handRestAngleDeg = 62.06f;

        private readonly RaycastHit2D[] _linecastHits = new RaycastHit2D[16];
        private readonly Collider2D[] _safeCheckHits = new Collider2D[8];
        private ContactFilter2D _solidWallFilter;
        private ContactFilter2D _hazardCheckFilter;
        private float _grappleBlockedTimer;
        private Vector2 _initialSpawnPos;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _grappleJoint = GetComponent<DistanceJoint2D>();
            TryGetComponent(out _adrenaline);
            if (_adrenaline != null) _adrenaline.OnAdrenalineChanged += HandleAdrenalineChanged;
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
            if (slashVisual != null)
            {
                _defaultSlashScale = slashVisual.transform.localScale;
                slashVisual.enabled = false;
            }

            _defaultGravity = _rb.gravityScale;
            _grappleJoint.enabled = false;
            _grappleJoint.autoConfigureDistance = false;
            _grappleJoint.maxDistanceOnly = true;

            _attackFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
            _treeFilter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
            _solidWallFilter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true,
                layerMask = groundLayers.value & ~grabbableLayers.value
            };
            _hazardCheckFilter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
            _initialSpawnPos = transform.position;
            LastSafePosition = _initialSpawnPos;

            var hlGo = new GameObject("BranchHighlight_Visual");
            _branchHighlightSr = hlGo.AddComponent<SpriteRenderer>();
            _branchHighlightSr.enabled = false;
            _fallbackHighlightSprite = CreateDiamondSprite(out _fallbackHighlightTex);

            _mouseLeftPromptSprite = Resources.Load<Sprite>("UI/ui_mouse_left");
            _mouseRightPromptSprite = Resources.Load<Sprite>("UI/ui_mouse_right");
            _keyWPromptSprite = Resources.Load<Sprite>("UI/ui_key_w");

            var prevGo = new GameObject("GrapplePreview_Line");
            _grapplePreviewLine = prevGo.AddComponent<LineRenderer>();
            _grapplePreviewLine.useWorldSpace = true;
            _grapplePreviewLine.positionCount = 2;
            _grapplePreviewLine.startWidth = 0.06f;
            _grapplePreviewLine.endWidth = 0.10f;
            _grapplePreviewLine.sortingOrder = 10;
            _grapplePreviewLine.material = new Material(Shader.Find("Sprites/Default"));
            _grapplePreviewLine.enabled = false;

            var promptGo = new GameObject("WorldPrompt_Icon");
            _worldPromptSr = promptGo.AddComponent<SpriteRenderer>();
            _worldPromptSr.sortingOrder = 22;
            _worldPromptSr.enabled = false;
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
            if (_adrenaline != null) _adrenaline.OnAdrenalineChanged -= HandleAdrenalineChanged;
            if (_branchHighlightSr != null) Destroy(_branchHighlightSr.gameObject);
            if (_grapplePreviewLine != null) Destroy(_grapplePreviewLine.gameObject);
            if (_worldPromptSr != null) Destroy(_worldPromptSr.gameObject);
            if (_fallbackHighlightSprite != null) Destroy(_fallbackHighlightSprite);
            if (_fallbackHighlightTex != null) Destroy(_fallbackHighlightTex);
        }

        private void HandleAdrenalineChanged(float current, float max)
        {
            if (current >= roarAdrenalineCost && !_wasRoarReady)
            {
                _wasRoarReady = true;
                GameJuice.Burst(_rb.position + Vector2.up * 0.4f, new Color(1f, 0.85f, 0.35f, 0.9f), 8, 3.8f, 0.14f);
            }
            else if (current < roarAdrenalineCost)
            {
                _wasRoarReady = false;
            }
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
            if (_pythonVfxTimer > 0f) _pythonVfxTimer -= Time.deltaTime;

            if (_isDead || Keyboard.current == null || Mouse.current == null) return;
            if (_isInCutscene)
            {
                _moveInput = 0f;
                _verticalInput = 0f;
                return;
            }
            if (Time.timeScale <= 0.001f || TutorialZone.IsModalBlockingInput || StageFlowManager.IsPauseBlockingInput || ProjectRimba.UI.HudController.IsDialogueActive || ProjectRimba.UI.CutscenePlayer.IsPlaying)
            {
                _moveInput = 0f;
                _verticalInput = 0f;
                return;
            }

            if (_netSnareTimer > 0f)
            {
                _moveInput = 0f;
                _verticalInput = 0f;
                _netSnareTimer -= Time.deltaTime;
                _netOverlayShakePhase += Time.deltaTime * 36f;
                bool mashed = Keyboard.current.spaceKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame;
                if (mashed)
                {
                    _netSnareTimer -= 0.38f;
                    if (_netOverlaySr != null) _netOverlaySr.transform.localScale = new Vector3(1.18f, 0.88f, 1f);
                    GameJuice.Burst(transform.position + Vector3.up * 0.35f, new Color(0.85f, 0.72f, 0.48f, 1f), 5, 3.6f, 0.12f);
                    if (_netSnareTimer <= 0f)
                    {
                        ClearNetSnare(true);
                        return;
                    }
                }
                if (_netOverlaySr != null)
                {
                    _netOverlaySr.transform.localPosition = new Vector3(Mathf.Sin(_netOverlayShakePhase) * 0.05f, 0.15f, 0f);
                    _netOverlaySr.transform.localScale = Vector3.Lerp(_netOverlaySr.transform.localScale, Vector3.one, Time.deltaTime * 14f);
                }
                if (_netSnareTimer <= 0f) ClearNetSnare(false);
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

            bool canGroundDash = IsGrounded;
            bool canAirDash = !IsGrounded && HasHornbillSkill && _airDashAvailable;
            if (!IsHealingActive && Keyboard.current.leftShiftKey.wasPressedThisFrame && (canGroundDash || canAirDash) && !IsClimbing && !IsGrappling && Time.time >= _nextDashTime && _dashTimer <= 0f)
            {
                StartDash(!canGroundDash);
            }

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (IsClimbing || IsGrappling)
            {
                _attackBufferUntil = 0f;
            }
            else
            {
                if (!IsHealingActive && !pointerOverUi && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    _attackBufferUntil = Time.unscaledTime + AttackBufferTime;
                }
                if (!IsHealingActive && Time.unscaledTime <= _attackBufferUntil && Time.time >= _nextAttackTime)
                {
                    _attackBufferUntil = 0f;
                    PerformAttack();
                }
            }

            if (!IsHealingActive && Keyboard.current.qKey.wasPressedThisFrame && Time.time >= _nextRoarTime)
            {
                TryPerformAumanRimba();
            }

            if (!IsHealingActive && !pointerOverUi && Mouse.current.rightButton.wasPressedThisFrame)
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

            if (_isInCutscene)
            {
                IsGrounded = Physics2D.OverlapCircle(_rb.position + groundCheckOffset, groundCheckRadius, groundLayers) != null;
                _wasGrounded = IsGrounded;
                _rb.gravityScale = _defaultGravity;
                _rb.linearVelocity = new Vector2(_cutsceneMoveDir * _cutsceneWalkSpeed, Mathf.Max(_rb.linearVelocity.y, -maxFallSpeed));
                return;
            }

            float prevVelY = _rb.linearVelocity.y;
            IsGrounded = Physics2D.OverlapCircle(_rb.position + groundCheckOffset, groundCheckRadius, groundLayers) != null;
            if (IsGrounded && !_wasGrounded && prevVelY <= -5f)
            {
                _visualSquash = new Vector3(1.22f, 0.80f, 1f);
                GameJuice.Play(SfxId.OuLand, Mathf.Clamp(Mathf.Abs(prevVelY) / 22f, 0.42f, 0.85f), 0.02f);
                _stepSfxTimer = 0.14f;
                GameJuice.Burst(_rb.position + groundCheckOffset, new Color(0.58f, 0.45f, 0.30f, 0.85f), 6, 3.2f, 0.13f);
            }
            _wasGrounded = IsGrounded;
            if (IsGrounded)
            {
                _airJumpAvailable = true;
                _airDashAvailable = true;
            }
            if (IsGrounded && !IsClimbing) _coyoteTicks = SecondsToTicks(coyoteTime);
            else if (_coyoteTicks > 0) _coyoteTicks--;

            if (!IsGrounded && !_pogoConsumedThisSwing && Time.time <= _pogoWindowUntil)
            {
                CheckActivePogoWindow();
            }

            int bufferTicksThisStep = _jumpBufferTicks;
            if (_jumpBufferTicks > 0) _jumpBufferTicks--;

            if (_pythonZipTimer > 0f)
            {
                _pythonZipTimer -= Time.fixedDeltaTime;
                if (_pythonZipTarget == null || (_pythonZipTargetInterface != null && !_pythonZipTargetInterface.CanBePythonTargeted))
                {
                    _pythonZipTimer = 0f;
                    _pythonZipTarget = null;
                    _pythonZipTargetInterface = null;
                    _rb.gravityScale = _defaultGravity;
                }
                else
                {
                    Vector2 targetPos = (Vector2)_pythonZipTarget.position + _pythonZipAnchorOffset;
                    Vector2 delta = targetPos - _rb.position;
                    float dist = delta.magnitude;
                    if (dist <= 1.65f || _pythonZipTimer <= 0f || IsSolidWallBlockingGrapple(_rb.position, targetPos))
                    {
                        _pythonZipTimer = 0f;
                        _rb.gravityScale = _defaultGravity;
                        _airJumpAvailable = true;
                        _airDashAvailable = true;
                        _grappleMomentumUntil = Time.time + 0.85f;
                        if (dist <= 2.4f) _pythonZipTargetInterface?.OnPythonZipped();
                        _rb.linearVelocity = new Vector2(_facingDir * 4.8f, 7.6f);
                        _pythonZipTarget = null;
                        _pythonZipTargetInterface = null;
                    }
                    else
                    {
                        _rb.gravityScale = 0f;
                        _rb.linearVelocity = (delta / dist) * pythonZipSpeed;
                        return;
                    }
                }
            }

            if (_dashTimer > 0f)
            {
                if (bufferTicksThisStep > 0 && (_coyoteTicks > 0 || (_isAirDashing && HasHornbillSkill && _airJumpAvailable)))
                {
                    _dashTimer = 0f;
                    _isAirDashing = false;
                    _rb.gravityScale = _defaultGravity;
                }
                else
                {
                    _dashTimer -= Time.fixedDeltaTime;
                    _dashStrikeWindowUntil = Time.time + 0.16f;
                    if (_isAirDashing)
                    {
                        _rb.gravityScale = 0f;
                        _rb.linearVelocity = new Vector2(_facingDir * dashSpeed, 0f);
                    }
                    else
                    {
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
                    }
                    if (_dashTimer <= 0f)
                    {
                        _isAirDashing = false;
                        _rb.gravityScale = (!IsGrounded && _rb.linearVelocity.y < 0f) ? _defaultGravity * fallGravityMultiplier : _defaultGravity;
                    }
                    return;
                }
            }

            if (IsGrappling)
            {
                _airJumpAvailable = true;
                _airDashAvailable = true;
                _rb.gravityScale = 3.0f;
                if (IsSolidWallBlockingGrapple(_rb.position, _grapplePoint))
                {
                    _grappleBlockedTimer += Time.fixedDeltaTime;
                    if (_grappleBlockedTimer >= 0.12f)
                    {
                        StopGrapple(false);
                        return;
                    }
                }
                else
                {
                    _grappleBlockedTimer = 0f;
                }

                if (Mathf.Abs(_moveInput) > 0.01f)
                {
                    Vector2 toAnchor = (_grapplePoint - _rb.position).normalized;
                    Vector2 tangent = new Vector2(toAnchor.y, -toAnchor.x);
                    if (tangent.x < 0f) tangent = -tangent;
                    _rb.AddForce(tangent * (_moveInput * swingPumpForce));
                }
                _rb.linearVelocity = Vector2.ClampMagnitude(_rb.linearVelocity, maxSwingSpeed);
                if (_activeBurningBranch != null && _activeBurningBranch.IsBurningActive)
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
                else if (_activeBurningBranch != null)
                {
                    _burningBranchHoldTimer = 0f;
                    _activeBurningBranch.SetHoldProgress(0f);
                }
                return;
            }

            if (IsClimbing)
            {
                _airJumpAvailable = true;
                _airDashAvailable = true;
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
                        GameJuice.Play(SfxId.OuJump, 0.68f, 0.02f);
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
                        if (Mathf.Abs(_verticalInput) > 0.1f)
                        {
                            _climbSfxTimer -= Time.fixedDeltaTime;
                            if (_climbSfxTimer <= 0f)
                            {
                                GameJuice.Play(SfxId.OuClimb, 0.52f, 0.02f);
                                _climbSfxTimer = 0.25f;
                            }
                        }
                        return;
                    }
                }
            }
            else if (Mathf.Abs(_verticalInput) > 0.1f && Time.time >= _climbCooldownUntil)
            {
                TryStartClimbing();
                if (IsClimbing) return;
            }
            else if (!IsGrounded && Mathf.Abs(_moveInput) > 0.1f && Time.time >= _climbCooldownUntil)
            {
                TryStartClimbing(airPushOnly: true);
                if (IsClimbing) return;
            }

            RaycastHit2D slopeHit = Physics2D.Raycast(_rb.position, Vector2.down, slopeCheckDistance, groundLayers);
            float slopeAngle = slopeHit.collider != null ? Vector2.Angle(slopeHit.normal, Vector2.up) : 0f;
            bool onWalkableSlope = IsGrounded && slopeHit.collider != null && slopeAngle > 1f && slopeAngle <= maxSlopeAngle;

            if (IsGrounded && slopeAngle < 10f && IsPositionSafeForRespawn(slopeHit.collider, _rb.position))
            {
                LastSafePosition = _rb.position;
            }

            Vector2 vel = _rb.linearVelocity;
            float effWalkSpeed = IsHealingActive ? walkSpeed * HealWalkSpeedMultiplier : walkSpeed;
            float accel = IsGrounded ? groundAccel : airAccel;

            if (bufferTicksThisStep > 0 && _coyoteTicks > 0)
            {
                _rb.gravityScale = _defaultGravity;
                vel.x = Mathf.MoveTowards(vel.x, _moveInput * effWalkSpeed, accel * Time.fixedDeltaTime);
                vel.y = jumpVelocity;
                _jumpBufferTicks = 0;
                _coyoteTicks = 0;
                _rb.linearVelocity = vel;
                _visualSquash = new Vector3(0.82f, 1.22f, 1f);
                GameJuice.Play(SfxId.OuJump, 0.72f, 0.02f);
                GameJuice.Burst(_rb.position + groundCheckOffset, new Color(0.66f, 0.56f, 0.38f, 0.8f), 6, 3.4f, 0.13f);
                return;
            }

            if (bufferTicksThisStep > 0 && HasHornbillSkill && _airJumpAvailable && !IsGrounded)
            {
                _airJumpAvailable = false;
                _jumpBufferTicks = 0;
                _rb.gravityScale = _defaultGravity;
                vel.x = Mathf.MoveTowards(vel.x, _moveInput * effWalkSpeed, airAccel * Time.fixedDeltaTime);
                vel.y = doubleJumpVelocity;
                _rb.linearVelocity = vel;
                _visualSquash = new Vector3(0.80f, 1.24f, 1f);
                GameJuice.Play(SfxId.OuDoubleJump, 0.78f, 0.0f);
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
                float targetSpeed = Mathf.MoveTowards(vel.magnitude * Mathf.Sign(vel.x == 0f ? _moveInput : vel.x), _moveInput * effWalkSpeed, accel * Time.fixedDeltaTime);
                Vector2 projected = tangent * targetSpeed;
                _rb.linearVelocity = new Vector2(projected.x, Mathf.Min(projected.y, jumpVelocity * 0.6f));
            }
            else
            {
                vel.x = Mathf.MoveTowards(vel.x, _moveInput * effWalkSpeed, accel * Time.fixedDeltaTime);
                if (!IsGrounded && vel.y < -maxFallSpeed) vel.y = -maxFallSpeed;
                _rb.linearVelocity = vel;
            }

            if (IsGrounded && Mathf.Abs(_rb.linearVelocity.x) > 1.2f)
            {
                _stepSfxTimer -= Time.fixedDeltaTime;
                if (_stepSfxTimer <= 0f)
                {
                    GameJuice.Play(SfxId.OuStep, 0.56f, 0.02f);
                    _stepSfxTimer = 0.25f;
                }
            }
            else
            {
                _stepSfxTimer = Mathf.Min(_stepSfxTimer, 0.06f);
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

            bool showGrappleLine = IsGrappling && HasPythonSkill;
            bool showCombatLine = !showGrappleLine && (_pythonZipTimer > 0f || _pythonVfxTimer > 0f);
            grappleLine.enabled = showGrappleLine || showCombatLine;
            if (showGrappleLine)
            {
                Vector3 handWorld = visualTransform != null
                    ? visualTransform.TransformPoint(swingHandVisualOffset)
                    : (Vector3)(_rb.position + new Vector2(_facingDir * 0.35f, 0.15f));
                grappleLine.SetPosition(0, handWorld);
                grappleLine.SetPosition(1, _grapplePoint);
            }
            else if (showCombatLine)
            {
                Vector3 startPos = _rb.position + new Vector2(_facingDir * 0.45f, 0.2f);
                Vector3 endPos = _pythonVfxTarget != null
                    ? (Vector2)_pythonVfxTarget.position + _pythonVfxTargetOffset
                    : _pythonVfxFallbackEnd;
                grappleLine.SetPosition(0, startPos);
                grappleLine.SetPosition(1, endPos);
            }
        }

        private void UpdateBranchHighlight()
        {
            if (_branchHighlightSr == null) return;

            _hasGrapplePreviewTarget = false;
            Collider2D branch = IsGrappling ? CurrentGrappledCollider : FindBestBranch();
            Collider2D enemyCol = null;
            IPythonTarget enemyTarget = null;
            bool enemyWins = false;
            if (!IsGrappling)
            {
                enemyCol = FindBestPythonEnemy(out enemyTarget);
                if (enemyCol != null && enemyTarget != null)
                {
                    if (branch == null)
                    {
                        enemyWins = true;
                    }
                    else
                    {
                        float enemyMouseDist = Vector2.Distance(enemyTarget.GetPythonAnchorWorld(), _mouseWorldPos);
                        float branchMouseDist = Vector2.Distance(branch.transform.position, _mouseWorldPos);
                        enemyWins = enemyMouseDist + 1.25f < branchMouseDist;
                    }
                }
            }

            if (enemyWins && enemyTarget != null && _fallbackHighlightSprite != null)
            {
                Vector2 anchor = enemyTarget.GetPythonAnchorWorld();
                _hasGrapplePreviewTarget = true;
                _grapplePreviewTargetPos = anchor;
                _grapplePreviewColor = enemyTarget.IsHeavyTarget
                    ? new Color(1f, 0.72f, 0.28f, 0.55f)
                    : new Color(0.35f, 1f, 0.72f, 0.55f);

                _branchHighlightSr.enabled = true;
                _branchHighlightSr.sprite = _fallbackHighlightSprite;
                _branchHighlightSr.flipX = false;
                _branchHighlightSr.sortingOrder = 12;
                _branchHighlightSr.transform.SetPositionAndRotation(anchor, Quaternion.identity);
                float pulse = 0.85f + 0.16f * Mathf.Sin(Time.time * 12f);
                _branchHighlightSr.transform.localScale = new Vector3(pulse, pulse, 1f);
                _branchHighlightSr.color = enemyTarget.IsHeavyTarget
                    ? new Color(1f, 0.68f, 0.25f, 0.92f)
                    : new Color(0.35f, 1f, 0.70f, 0.92f);
            }
            else
            {
                Collider2D target = branch;
                Color col = IsGrappling ? new Color(0.4f, 1f, 0.5f, 0.9f) : new Color(0.85f, 1f, 0.35f, 0.85f);
                if (!IsGrappling && target != null)
                {
                    _hasGrapplePreviewTarget = true;
                    _grapplePreviewTargetPos = target.transform.position;
                    _grapplePreviewColor = new Color(0.84f, 0.95f, 0.61f, 0.45f);
                }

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

            bool blockUi = _isDead || _isInCutscene || ProjectRimba.UI.CutscenePlayer.IsPlaying || ProjectRimba.UI.HudController.IsDialogueActive;
            if (_grapplePreviewLine != null)
            {
                bool showPrev = _hasGrapplePreviewTarget && !IsGrappling && !blockUi;
                _grapplePreviewLine.enabled = showPrev;
                if (showPrev)
                {
                    Vector2 handPos = (Vector2)transform.position + Vector2.up * 0.75f;
                    _grapplePreviewLine.SetPosition(0, new Vector3(handPos.x, handPos.y, 0f));
                    _grapplePreviewLine.SetPosition(1, new Vector3(_grapplePreviewTargetPos.x, _grapplePreviewTargetPos.y, 0f));
                    _grapplePreviewLine.startColor = new Color(_grapplePreviewColor.r, _grapplePreviewColor.g, _grapplePreviewColor.b, 0.18f);
                    _grapplePreviewLine.endColor = _grapplePreviewColor;
                }
            }

            UpdateWorldPromptIcon(blockUi);
        }

        private void UpdateWorldPromptIcon(bool blockUi)
        {
            if (_worldPromptSr == null) return;
            if (blockUi)
            {
                _worldPromptSr.enabled = false;
                return;
            }

            float bob = Mathf.Round(Mathf.Sin(Time.time * 6.5f) * 2f) / 16f;
            if (_hasGrapplePreviewTarget && !IsGrappling && _mouseRightPromptSprite != null)
            {
                _worldPromptSr.enabled = true;
                _worldPromptSr.sprite = _mouseRightPromptSprite;
                _worldPromptSr.transform.position = new Vector3(_grapplePreviewTargetPos.x, _grapplePreviewTargetPos.y + 1.15f + bob, 0f);
                _worldPromptSr.transform.localScale = Vector3.one;
                _worldPromptSr.color = Color.white;
                return;
            }

            if (!IsGrounded && !IsGrappling && !IsClimbing && _rb.linearVelocity.y < 1.5f && _mouseLeftPromptSprite != null && HasPogoTargetBelow())
            {
                _worldPromptSr.enabled = true;
                _worldPromptSr.sprite = _mouseLeftPromptSprite;
                _worldPromptSr.transform.position = new Vector3(_rb.position.x, _rb.position.y - 1.15f + bob, 0f);
                _worldPromptSr.transform.localScale = Vector3.one;
                _worldPromptSr.color = new Color(1f, 0.95f, 0.85f, 0.95f);
                return;
            }

            if (!IsClimbing && !IsGrappling && _keyWPromptSprite != null && TryFindNearbyClimbable(out Vector2 climbPos))
            {
                _worldPromptSr.enabled = true;
                _worldPromptSr.sprite = _keyWPromptSprite;
                _worldPromptSr.transform.position = new Vector3(climbPos.x, _rb.position.y + 1.55f + bob, 0f);
                _worldPromptSr.transform.localScale = Vector3.one;
                _worldPromptSr.color = Color.white;
                return;
            }

            _worldPromptSr.enabled = false;
        }

        private bool TryFindNearbyClimbable(out Vector2 climbPos)
        {
            climbPos = _rb.position;
            int count = Physics2D.OverlapBox(_rb.position, treeCheckSize + new Vector2(0.8f, 0.4f), 0f, _treeFilter, _hitResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col != null && col.TryGetComponent(out ClimbableTree tree))
                {
                    if (IsGrounded && tree.AutoMantleDir != 0 && _rb.position.y >= tree.ClimbBounds.max.y - 0.85f) continue;
                    climbPos = new Vector2(tree.transform.position.x, _rb.position.y);
                    return true;
                }
            }
            return false;
        }

        private void StartDash(bool isAirDash)
        {
            if (IsGrappling) StopGrapple(false);
            if (IsClimbing) StopClimbing();

            _dashTimer = dashDuration;
            _isAirDashing = isAirDash;
            _dashStrikeWindowUntil = Time.time + dashDuration + 0.16f;
            _nextDashTime = Time.time + dashCooldown;
            if (isAirDash)
            {
                _airDashAvailable = false;
                _rb.gravityScale = 0f;
                _rb.linearVelocity = new Vector2(_facingDir * dashSpeed, 0f);
                _visualSquash = new Vector3(1.28f, 0.76f, 1f);
                GameJuice.Play(SfxId.OuDash, 0.80f, 0.02f);
                GameJuice.Burst(_rb.position, new Color(1f, 0.847f, 0.459f, 0.95f), 10, 4.8f, 0.15f);
            }
            else
            {
                _rb.gravityScale = _defaultGravity;
                _rb.linearVelocity = new Vector2(_facingDir * dashSpeed, _rb.linearVelocity.y);
                _visualSquash = new Vector3(1.26f, 0.78f, 1f);
                GameJuice.Play(SfxId.OuDash, 0.78f, 0.02f);
                GameJuice.Burst(_rb.position + groundCheckOffset, new Color(0.75f, 0.58f, 0.35f, 0.9f), 8, 4.5f, 0.14f);
            }
        }

        public bool TryConsumePogoFromHazard(Vector3 hazardPos)
        {
            if (IsGrounded || _pogoConsumedThisSwing || Time.time > _pogoWindowUntil) return false;
            TriggerPogoBounce(hazardPos, triggerFeedback: true);
            return true;
        }

        private static bool IsLivingEnemy(Collider2D col)
        {
            if (col == null) return false;
            if (col.TryGetComponent(out AxeLumberjack logger) && logger.IsDefeated) return false;
            if (col.TryGetComponent(out TorchLogger torch) && torch.IsDefeated) return false;
            if (col.TryGetComponent(out ChainsawLogger chain) && chain.IsDefeated) return false;
            if (col.TryGetComponent(out NetTrapper trapper) && trapper.IsDefeated) return false;
            if (col.TryGetComponent(out ArsonistBoss boss) && boss.IsDefeated) return false;
            return col.TryGetComponent(out IDamageable _);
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
                if ((enemyLayers.value & layerBit) != 0 && IsLivingEnemy(col)) return true;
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
                if (IsLivingEnemy(col)) return true;
            }
            return false;
        }

        private void CheckActivePogoWindow()
        {
            Vector2 hitOrigin = _rb.position + Vector2.down * PogoCheckOffsetY;
            _attackFilter.layerMask = enemyLayers | pogoableLayers;
            int count = Physics2D.OverlapCircle(hitOrigin, PogoCheckRadius, _attackFilter, _hitResults);
            bool hitEnemy = false;
            bool hitLivingActor = false;
            bool pogoTriggered = false;
            bool momentumStrike = IsGrappling || (!IsGrounded && Time.time <= _grappleMomentumUntil);
            float dmg = momentumStrike ? attackDamage * 2f : attackDamage;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;
                int layerBit = 1 << col.gameObject.layer;
                if ((enemyLayers.value & layerBit) != 0 && IsLivingEnemy(col) && col.TryGetComponent(out IDamageable target))
                {
                    if (col.GetComponent<AxeLumberjack>() != null || col.GetComponent<TorchLogger>() != null || col.GetComponent<ChainsawLogger>() != null || col.GetComponent<ArsonistBoss>() != null)
                    {
                        hitLivingActor = true;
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

            if (hitEnemy) ApplyAttackHitFeedback(hitOrigin, hitLivingActor, momentumStrike);
            if (pogoTriggered) TriggerPogoBounce(hitOrigin, !hitEnemy);
        }

        private void PerformAttack()
        {
            Vector2 aimOrigin = _rb.position + Vector2.up * 1.15f;
            Vector2 toMouse = _mouseWorldPos - aimOrigin;
            Vector2 attackDir;
            if (_verticalInput < -0.5f && !IsGrounded)
            {
                attackDir = Vector2.down;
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
            else if (toMouse.y > 0.8f && toMouse.y > Mathf.Abs(toMouse.x) * 1.15f)
            {
                attackDir = Vector2.up;
            }
            else
            {
                attackDir = toMouse.x >= 0f ? Vector2.right : Vector2.left;
                _facingDir = attackDir.x;
                transform.localScale = new Vector3(_facingDir, 1f, 1f);
            }

            OnAttack?.Invoke(attackDir);

            bool isDownPogoSwing = attackDir == Vector2.down && !IsGrounded;
            bool isDashStrike = !isDownPogoSwing && (IsDashing || Time.time <= _dashStrikeWindowUntil);
            bool isPythonSlam = !isDownPogoSwing && !isDashStrike && Time.time <= _pythonSlamReadyUntil;
            bool momentumStrike = IsGrappling || (!IsGrounded && Time.time <= _grappleMomentumUntil);

            float dmg;
            Vector2 hitOrigin;
            float hitRadius;
            bool isComboFinisher = false;
            float slashScaleMul = 1.0f;
            Color slashTint = Color.white;

            if (isDownPogoSwing)
            {
                _nextAttackTime = Time.time + attackCooldown;
                _pogoWindowUntil = Time.time + PogoWindowDuration;
                _pogoConsumedThisSwing = false;
                hitOrigin = _rb.position + Vector2.down * PogoCheckOffsetY;
                hitRadius = PogoCheckRadius;
                dmg = momentumStrike ? attackDamage * 2f : attackDamage;
            }
            else if (isDashStrike)
            {
                _dashTimer = 0f;
                _isAirDashing = false;
                _dashStrikeWindowUntil = 0f;
                _rb.gravityScale = _defaultGravity;
                _rb.linearVelocity = new Vector2(_facingDir * dashSpeed * 0.85f, Mathf.Max(_rb.linearVelocity.y, 1.5f));
                if (TryGetComponent(out PlayerHealth ph)) ph.GrantBriefInvincibility(dashStrikeIFrames);

                _comboStep = 1;
                _comboResetTime = Time.time + comboResetWindow;
                _nextAttackTime = Time.time + comboQuickCooldown;
                hitOrigin = _rb.position + attackDir * (attackRange * 1.2f);
                hitRadius = attackRadius * 1.35f;
                dmg = momentumStrike ? dashStrikeDamage * 2f : dashStrikeDamage;
                slashScaleMul = 1.38f;
                slashTint = new Color(0.659f, 0.941f, 0.478f, 1f);
            }
            else if (isPythonSlam)
            {
                _pythonSlamReadyUntil = 0f;
                isComboFinisher = true;
                dmg = momentumStrike ? comboHit3Damage * 2f : comboHit3Damage;
                hitRadius = attackRadius * 1.45f;
                _nextAttackTime = Time.time + comboFinisherCooldown;
                _comboStep = 0;
                _comboResetTime = 0f;
                slashScaleMul = 1.48f;
                slashTint = new Color(0.42f, 1f, 0.72f, 1f);
                hitOrigin = _rb.position + attackDir * attackRange;
                if (IsGrounded) _rb.linearVelocity = new Vector2(_facingDir * 7.0f, _rb.linearVelocity.y);
                _visualSquash = new Vector3(1.28f, 0.80f, 1f);
            }
            else
            {
                if (Time.time > _comboResetTime) _comboStep = 0;
                int step = _comboStep;
                float baseDmg = step == 0 ? comboHit1Damage : (step == 1 ? comboHit2Damage : comboHit3Damage);
                dmg = momentumStrike ? baseDmg * 2f : baseDmg;

                if (step >= 2)
                {
                    isComboFinisher = true;
                    hitRadius = attackRadius * 1.35f;
                    _nextAttackTime = Time.time + comboFinisherCooldown;
                    _comboStep = 0;
                    _comboResetTime = 0f;
                    slashScaleMul = 1.42f;
                    slashTint = new Color(1f, 0.847f, 0.459f, 1f);
                    if (IsGrounded) _rb.linearVelocity = new Vector2(_facingDir * 6.5f, _rb.linearVelocity.y);
                    _visualSquash = new Vector3(1.24f, 0.84f, 1f);
                }
                else
                {
                    hitRadius = attackRadius;
                    _nextAttackTime = Time.time + comboQuickCooldown;
                    _comboStep = step + 1;
                    _comboResetTime = Time.time + comboResetWindow;
                    slashScaleMul = step == 1 ? 1.15f : 1.0f;
                    slashTint = step == 1 ? new Color(1f, 0.94f, 0.82f, 1f) : Color.white;
                }
                hitOrigin = _rb.position + attackDir * attackRange;
            }

            if (isComboFinisher || isDashStrike)
                GameJuice.Play(SfxId.OuSwipeHeavy, 0.80f, 0.02f);
            else
                GameJuice.Play(SfxId.OuSwipe, 0.68f, 0.02f);

            ShowSlashVisual(hitOrigin, attackDir, slashScaleMul, slashTint);

            _attackFilter.layerMask = enemyLayers | pogoableLayers;
            int count = Physics2D.OverlapCircle(hitOrigin, hitRadius, _attackFilter, _hitResults);
            bool hitEnemy = false;
            bool hitLivingActor = false;
            bool pogoTriggered = false;
            float knockSign = Mathf.Abs(attackDir.x) > 0.1f ? Mathf.Sign(attackDir.x) : _facingDir;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;

                int layerBit = 1 << col.gameObject.layer;
                if ((enemyLayers.value & layerBit) != 0 && IsLivingEnemy(col) && col.TryGetComponent(out IDamageable target))
                {
                    if (col.GetComponent<AxeLumberjack>() != null || col.GetComponent<TorchLogger>() != null || col.GetComponent<ChainsawLogger>() != null || col.GetComponent<ArsonistBoss>() != null)
                    {
                        hitLivingActor = true;
                    }
                    target.TakeDamage(dmg, isComboFinisher ? new Vector2(knockSign, 0.15f).normalized : -attackDir);
                    if (isPythonSlam && col.TryGetComponent(out IKnockbackable slamKb))
                    {
                        slamKb.ApplyHeavyKnockback(new Vector2(knockSign * 16.0f, 0f), 0.52f, interruptHeavy: true);
                    }
                    else if (isComboFinisher && col.TryGetComponent(out IKnockbackable kb))
                    {
                        kb.ApplyHeavyKnockback(new Vector2(knockSign * 14.5f, 0f), 0.48f, interruptHeavy: false);
                    }
                    else if (isDashStrike && col.TryGetComponent(out IKnockbackable dashKb))
                    {
                        dashKb.ApplyHeavyKnockback(new Vector2(knockSign * 9.5f, 0f), 0.32f, interruptHeavy: false);
                    }
                    hitEnemy = true;
                }

                if (isDownPogoSwing && ((enemyLayers.value & layerBit) != 0 || (col.TryGetComponent(out Hazard hz) && hz.AllowPogo)))
                {
                    pogoTriggered = true;
                }
            }

            if (hitLivingActor && !isDownPogoSwing && !isDashStrike && Mathf.Abs(attackDir.x) > 0.5f)
            {
                _rb.linearVelocity = new Vector2(-Mathf.Sign(attackDir.x) * 3.8f, _rb.linearVelocity.y);
            }

            if (hitEnemy)
            {
                ApplyAttackHitFeedback(hitOrigin, hitLivingActor, momentumStrike, isComboFinisher);
                if (isComboFinisher)
                {
                    TriggerFeedback(0.24f, 0.14f, 0.06f);
                    GameJuice.Burst(hitOrigin, isPythonSlam ? new Color(0.42f, 1f, 0.72f, 1f) : new Color(1f, 0.847f, 0.459f, 1f), 14, 7.2f, 0.18f);
                    if (isPythonSlam && hitLivingActor) StyleTracker.RecordStyle("BANTING PITON!", 200, "python_slam", (Vector3)hitOrigin + Vector3.up * 1.1f);
                }
                else if (isDashStrike && hitLivingActor)
                {
                    if (_adrenaline != null) _adrenaline.AddAdrenaline(25f);
                    TriggerFeedback(0.22f, 0.12f, 0.05f);
                    StyleTracker.RecordStyle("DASH STRIKE!", 150, "dash_strike", (Vector3)hitOrigin + Vector3.up * 1.1f);
                }
            }
            if (pogoTriggered) TriggerPogoBounce(hitOrigin, !hitEnemy);
        }

        private void TryPerformAumanRimba()
        {
            if (_adrenaline == null || !_adrenaline.TrySpendAdrenaline(roarAdrenalineCost)) return;

            _nextRoarTime = Time.time + roarCooldown;
            _visualSquash = new Vector3(1.30f, 0.80f, 1f);
            Vector2 center = _rb.position + Vector2.up * 0.6f;

            _attackFilter.layerMask = enemyLayers;
            int count = Physics2D.OverlapCircle(center, roarRadius, _attackFilter, _hitResults);
            int hitCount = 0;
            int reflectedCount = 0;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;

                float pushSign = col.transform.position.x >= center.x ? 1f : -1f;
                Vector2 pushDir = new Vector2(pushSign, 0.2f).normalized;

                if (col.GetComponent<AxeProjectile>() != null || col.GetComponent<FireProjectile>() != null || col.GetComponent<AerosolBombProjectile>() != null)
                {
                    if (col.TryGetComponent(out IDamageable proj))
                    {
                        proj.TakeDamage(1f, pushDir);
                        reflectedCount++;
                    }
                    continue;
                }

                if (IsLivingEnemy(col) && col.TryGetComponent(out IDamageable target))
                {
                    target.TakeDamage(roarDamage, pushDir);
                    if (col.TryGetComponent(out IKnockbackable kb))
                    {
                        kb.ApplyHeavyKnockback(new Vector2(pushSign * 15.5f, 0f), 0.52f, interruptHeavy: true);
                    }
                    hitCount++;
                }
            }

            SpawnAumanRing(center, roarRadius);
            GameJuice.Play(SfxId.OuRoar, 0.92f, 0.01f);
            GameJuice.Burst(center, new Color(1f, 0.85f, 0.42f, 1f), 20, 8.0f, 0.22f);
            TriggerFeedback(0.32f, 0.20f, 0.055f);

            if (reflectedCount > 0)
            {
                StyleTracker.RecordStyle("AUMAN PANTUL!", 300, "roar", (Vector3)center + Vector3.up * 1.3f);
            }
            else if (hitCount > 0)
            {
                StyleTracker.RecordStyle("AUMAN RIMBA!", 250, "roar", (Vector3)center + Vector3.up * 1.3f);
            }
        }

        private static void SpawnAumanRing(Vector2 center, float targetRadius)
        {
            var ringGo = new GameObject("Auman_Rimba_Ring");
            ringGo.transform.position = center;
            var ring = ringGo.AddComponent<AumanRingVfx>();
            ring.Initialize(0.6f, targetRadius, 0.26f, new Color(1f, 0.85f, 0.42f, 0.95f));
        }

        private void ApplyAttackHitFeedback(Vector2 hitOrigin, bool hitLivingLogger, bool momentumStrike, bool isComboFinisher = false)
        {
            if (_adrenaline != null) _adrenaline.AddAdrenaline(adrenalinePerHit);
            bool heavyHit = (hitLivingLogger && momentumStrike) || isComboFinisher;
            GameJuice.Play(heavyHit ? SfxId.OuHitHeavy : SfxId.OuHit, heavyHit ? 0.88f : 0.82f, 0.02f);

            if (hitLivingLogger && momentumStrike)
            {
                _grappleMomentumUntil = 0f;
                TriggerFeedback(0.28f, 0.16f, 0.075f);
                GameJuice.Burst(hitOrigin, new Color(1f, 0.65f, 0.2f, 1f), 16, 7f, 0.18f);
                StyleTracker.RecordStyle("MOMENTUM STRIKE!", 200, "momentum", (Vector3)hitOrigin + Vector3.up * 1.1f);
            }
            else
            {
                TriggerFeedback(0.18f, 0.1f, 0.04f);
                GameJuice.Burst(hitOrigin, new Color(1f, 0.85f, 0.35f, 1f), 9, 5.5f, 0.15f);
            }
        }

        private void TriggerPogoBounce(Vector3 fxPos, bool triggerFeedback)
        {
            _pogoConsumedThisSwing = true;
            _airJumpAvailable = true;
            _airDashAvailable = true;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, pogoVelocity);
            _visualSquash = new Vector3(0.80f, 1.26f, 1f);
            GameJuice.Play(SfxId.OuPogo, 0.82f, 0.02f);
            GameJuice.Burst(fxPos, new Color(0.65f, 1f, 0.45f, 1f), 10, 6f, 0.15f);
            if (triggerFeedback) TriggerFeedback(0.12f, 0.07f, 0.02f);
        }

        private void ShowSlashVisual(Vector2 origin, Vector2 dir, float scaleMul = 1f, Color? tint = null)
        {
            if (slashVisual == null) return;
            slashVisual.transform.position = origin;
            slashVisual.transform.localScale = new Vector3(
                Mathf.Abs(_defaultSlashScale.x) * _facingDir * scaleMul,
                Mathf.Abs(_defaultSlashScale.y) * scaleMul,
                _defaultSlashScale.z);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            slashVisual.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            slashVisual.flipY = dir.x < -0.5f;
            slashVisual.color = tint ?? Color.white;
            slashVisual.enabled = true;
            _slashTimer = 0.09f;
        }

        private bool IsSolidWallBlockingGrapple(Vector2 from, Vector2 to)
        {
            _solidWallFilter.layerMask = groundLayers.value & ~grabbableLayers.value;
            int hits = Physics2D.Linecast(from, to, _solidWallFilter, _linecastHits);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _linecastHits[i].collider;
                if (col == null || col.isTrigger || col.usedByEffector) continue;
                if (col.GetComponent<PlatformEffector2D>() != null) continue;
                if (col.GetComponentInParent<CrumblingPlatform>() != null) continue;
                return true;
            }
            return false;
        }

        private bool IsPositionSafeForRespawn(Collider2D groundCol, Vector2 pos)
        {
            if (groundCol == null || groundCol.TryGetComponent<Hazard>(out _)) return false;
            if (groundCol.GetComponentInParent<CrumblingPlatform>() != null) return false;
            if (groundCol.GetComponentInParent<DropLogCrane>() != null) return false;

            if (!Physics2D.Raycast(pos + new Vector2(-0.35f, 0f), Vector2.down, slopeCheckDistance, groundLayers)) return false;
            if (!Physics2D.Raycast(pos + new Vector2(0.35f, 0f), Vector2.down, slopeCheckDistance, groundLayers)) return false;

            int nearby = Physics2D.OverlapCircle(pos, 0.45f, _hazardCheckFilter, _safeCheckHits);
            for (int i = 0; i < nearby; i++)
            {
                if (_safeCheckHits[i] != null && _safeCheckHits[i].TryGetComponent<Hazard>(out _))
                {
                    return false;
                }
            }
            return true;
        }

        public Vector2 GetSafeRespawnPosition()
        {
            if (LastSafePosition.y > -4f)
            {
                return LastSafePosition;
            }
            return CheckpointTotem.HasActiveCheckpoint ? CheckpointTotem.ActiveCheckpointPos : _initialSpawnPos;
        }

        private Collider2D FindBestBranch()
        {
            _attackFilter.layerMask = grabbableLayers;
            int count = Physics2D.OverlapCircle(_rb.position, EffectiveGrappleRange, _attackFilter, _hitResults);
            Collider2D best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null) continue;
                if (IsSolidWallBlockingGrapple(_rb.position, col.transform.position)) continue;

                float distToMouse = Vector2.Distance(col.transform.position, _mouseWorldPos);
                if (distToMouse < bestScore)
                {
                    bestScore = distToMouse;
                    best = col;
                }
            }
            return best;
        }

        private Collider2D FindBestPythonEnemy(out IPythonTarget bestTarget)
        {
            bestTarget = null;
            if (!HasPythonSkill || Time.time < _nextPythonCombatTime) return null;

            _attackFilter.layerMask = enemyLayers;
            int count = Physics2D.OverlapCircle(_rb.position, pythonCombatRange, _attackFilter, _hitResults);
            Collider2D bestCol = null;
            float bestMouseDist = 4.5f;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col == null || !col.TryGetComponent(out IPythonTarget pt) || !pt.CanBePythonTargeted) continue;
                Vector2 anchor = pt.GetPythonAnchorWorld();
                if (IsSolidWallBlockingGrapple(_rb.position + Vector2.up * 0.4f, anchor)) continue;

                float mouseDist = Vector2.Distance(anchor, _mouseWorldPos);
                if (mouseDist < bestMouseDist)
                {
                    bestMouseDist = mouseDist;
                    bestCol = col;
                    bestTarget = pt;
                }
            }
            return bestCol;
        }

        private void ExecutePythonCombat(Collider2D enemyCol, IPythonTarget target)
        {
            Vector2 anchor = target.GetPythonAnchorWorld();
            float dirX = anchor.x >= _rb.position.x ? 1f : -1f;
            _facingDir = dirX;
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * _facingDir, transform.localScale.y, transform.localScale.z);

            _nextPythonCombatTime = Time.time + pythonCombatCooldown;
            _pythonVfxTimer = 0.24f;
            _pythonVfxTarget = enemyCol.transform;
            _pythonVfxTargetOffset = anchor - (Vector2)enemyCol.transform.position;
            _pythonVfxFallbackEnd = anchor;

            if (!target.IsHeavyTarget)
            {
                Vector2 pullDest = new Vector2(_rb.position.x + _facingDir * 1.65f, _rb.position.y + groundCheckOffset.y + 0.05f);
                int wallHits = Physics2D.Raycast(_rb.position + Vector2.up * 0.5f, new Vector2(_facingDir, 0f), _solidWallFilter, _linecastHits, 2.0f);
                for (int i = 0; i < wallHits; i++)
                {
                    Collider2D wc = _linecastHits[i].collider;
                    if (wc == null || wc.isTrigger || wc.usedByEffector || wc.GetComponent<PlatformEffector2D>() != null) continue;
                    if (_linecastHits[i].distance < 1.65f)
                    {
                        pullDest.x = _rb.position.x + _facingDir * Mathf.Max(0.75f, _linecastHits[i].distance - 0.55f);
                        break;
                    }
                }
                target.OnPythonPulled(pullDest, 0.75f);
                _pythonSlamReadyUntil = Time.time + pythonSlamWindow;
                _visualSquash = new Vector3(1.18f, 0.86f, 1f);
                GameJuice.Play(SfxId.OuGrapple, 0.90f, 0.02f);
                GameJuice.Burst(anchor, new Color(0.35f, 1f, 0.70f, 1f), 10, 5.5f, 0.16f);
                TriggerFeedback(0.14f, 0.09f, 0.035f);
                StyleTracker.RecordStyle("TARIK PITON!", 120, "python_pull", (Vector3)anchor + Vector3.up * 0.9f);
            }
            else
            {
                if (IsClimbing) StopClimbing();
                if (_dashTimer > 0f)
                {
                    _dashTimer = 0f;
                    _isAirDashing = false;
                }
                _pythonZipTimer = 0.22f;
                _pythonZipTarget = enemyCol.transform;
                _pythonZipTargetInterface = target;
                _pythonZipAnchorOffset = _pythonVfxTargetOffset;
                if (TryGetComponent(out PlayerHealth ph)) ph.GrantBriefInvincibility(0.24f);
                _visualSquash = new Vector3(1.26f, 0.78f, 1f);
                GameJuice.Play(SfxId.OuGrapple, 0.92f, 0.02f);
                GameJuice.Burst(anchor, new Color(1f, 0.68f, 0.25f, 1f), 10, 5.5f, 0.16f);
                StyleTracker.RecordStyle("TERJANG PITON!", 120, "python_zip", (Vector3)anchor + Vector3.up * 0.9f);
            }
        }

        private void TryStartGrapple()
        {
            Collider2D branch = FindBestBranch();
            Collider2D enemyCol = FindBestPythonEnemy(out IPythonTarget enemyTarget);
            if (branch != null)
            {
                if (enemyCol != null && enemyTarget != null
                    && Vector2.Distance(enemyTarget.GetPythonAnchorWorld(), _mouseWorldPos) + 1.25f < Vector2.Distance(branch.transform.position, _mouseWorldPos))
                {
                    ExecutePythonCombat(enemyCol, enemyTarget);
                    return;
                }
            }
            else if (enemyCol != null && enemyTarget != null)
            {
                ExecutePythonCombat(enemyCol, enemyTarget);
                return;
            }
            else
            {
                return;
            }

            if (IsClimbing) StopClimbing();
            if (_dashTimer > 0f)
            {
                _dashTimer = 0f;
                _rb.gravityScale = _defaultGravity;
            }

            IsGrappling = true;
            _grappleBlockedTimer = 0f;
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
            GameJuice.Play(SfxId.OuGrapple, 0.78f, 0.02f);
            GameJuice.Burst(_grapplePoint, new Color(0.55f, 0.95f, 0.45f, 1f), 7, 4f, 0.14f);
        }

        private void TryStartClimbing(bool airPushOnly = false)
        {
            int count = Physics2D.OverlapBox(_rb.position, treeCheckSize, 0f, _treeFilter, _hitResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitResults[i];
                if (col != null && col.TryGetComponent(out ClimbableTree tree))
                {
                    if (airPushOnly && (tree.AutoMantleDir == 0 || Mathf.Sign(_moveInput) != Mathf.Sign(tree.AutoMantleDir))) continue;
                    if (IsGrounded && _verticalInput < -0.1f) return;
                    if (tree.AutoMantleDir != 0 && IsGrounded && _rb.position.y >= tree.ClimbBounds.max.y - 0.85f) continue;
                    IsClimbing = true;
                    _currentTree = tree;
                    _rb.gravityScale = 0f;
                    _rb.linearVelocity = Vector2.zero;
                    GameJuice.Play(SfxId.OuClimb, 0.58f, 0.02f);
                    _climbSfxTimer = 0.24f;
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
            _dashStrikeWindowUntil = 0f;
            _pythonZipTimer = 0f;
            _pythonZipTarget = null;
            _pythonZipTargetInterface = null;
            _pythonVfxTimer = 0f;
            _pythonVfxTarget = null;
            _pythonSlamReadyUntil = 0f;
            _comboStep = 0;
            _comboResetTime = 0f;
            _rb.gravityScale = _defaultGravity;
        }

        public void ForceStopGrapple()
        {
            if (IsGrappling) StopGrapple(false);
        }

        private void StopGrapple(bool applyBoost)
        {
            IsGrappling = false;
            _grappleBlockedTimer = 0f;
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

    internal class AumanRingVfx : MonoBehaviour
    {
        private const int Segments = 24;
        private LineRenderer _lr;
        private float _startRadius;
        private float _endRadius;
        private float _duration;
        private float _elapsed;
        private Color _baseColor;

        private Material _mat;

        public void Initialize(float startRadius, float endRadius, float duration, Color color)
        {
            _startRadius = startRadius;
            _endRadius = endRadius;
            _duration = Mathf.Max(0.05f, duration);
            _baseColor = color;
            _lr = gameObject.AddComponent<LineRenderer>();
            _lr.useWorldSpace = false;
            _lr.loop = true;
            _lr.positionCount = Segments;
            _lr.startWidth = 0.24f;
            _lr.endWidth = 0.24f;
            _lr.sortingOrder = 14;
            _mat = new Material(Shader.Find("Sprites/Default"));
            _lr.sharedMaterial = _mat;
            UpdateRing(0f);
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            UpdateRing(t);
            if (_elapsed >= _duration) Destroy(gameObject);
        }

        private void UpdateRing(float t)
        {
            if (_lr == null) return;
            float r = Mathf.Lerp(_startRadius, _endRadius, 1f - (1f - t) * (1f - t));
            Color c = _baseColor;
            c.a *= 1f - t;
            _lr.startColor = c;
            _lr.endColor = c;
            _lr.startWidth = Mathf.Lerp(0.28f, 0.05f, t);
            _lr.endWidth = _lr.startWidth;
            for (int i = 0; i < Segments; i++)
            {
                float ang = (i / (float)Segments) * Mathf.PI * 2f;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f));
            }
        }
    }
}
