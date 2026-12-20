using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Enemy
{
    /// <summary>
    /// Final Boss Latar 1: Si Pembakar Hutan (Mandor Kaleng Api).
    /// Hollow Knight-style 3-phase fight with stagger breaks, phase roars, walk-jet sweeps, triple bomb volleys, and edge fires.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ArsonistBoss : MonoBehaviour, IDamageable, IPythonTarget
    {
        private enum State
        {
            Dormant,
            IdleMove,
            PhaseRoar,
            FlameBackstep,
            AerosolJetTelegraph,
            AerosolJetActive,
            WalkJetSweepTelegraph,
            WalkJetSweepActive,
            AerosolBombTelegraph,
            AerosolBombThrow,
            CanopySweepTelegraph,
            CanopySweepIgnite,
            ReloadCan,
            Staggered,
            Defeated
        }

        [Header("Stats & Arena")]
        [SerializeField] private float maxHp = 780f;
        [SerializeField] private float moveSpeed = 2.8f;
        [SerializeField] private float activateAtX = 402.5f;
        [SerializeField] private float arenaMinX = 401.5f;
        [SerializeField] private float arenaMaxX = 444.5f;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private GameObject entryGate;
        [SerializeField] private BurningBranch[] arenaBranches;
        [SerializeField] private GameObject aerosolBombPrefab;
        [SerializeField] private Sprite firePoolSprite;
        [SerializeField] private Sprite jetGlowSprite;
        [SerializeField] private Sprite[] firePoolAnimFrames;
        [SerializeField] private Sprite[] jetAnimFrames;

        [Header("UI & Flow")]
        [SerializeField] private GameObject bossHudRoot;
        [SerializeField] private Image bossHpFillImage;
        [SerializeField] private Text bossNameText;
        [SerializeField] private StageFlowManager stageFlow;

        public static ArsonistBoss ActiveInstance { get; private set; }

        public bool IsDefeated => _state == State.Defeated;
        public event Action<float, float> OnHealthChanged;
        public event Action OnEncounterStarted;
        public event Action OnDefeated;

        private const float StaggerDamageThreshold = 170f;
        public bool IsHeavyTarget => true;
        public bool CanBePythonTargeted => _state != State.Dormant && _state != State.Defeated;
        public Vector2 GetPythonAnchorWorld() => (Vector2)transform.position + Vector2.up * 2.2f;
        public void OnPythonPulled(Vector2 pullTargetWorld, float stunDuration) { }
        public void OnPythonZipped() { GameJuice.Burst(GetPythonAnchorWorld(), new Color(1f, 0.72f, 0.28f, 1f), 8, 4.5f, 0.14f); }

        private const int TelegraphArcSegments = 10;
        private const float AimLockBeforeFire = 0.22f;
        private State _state = State.Dormant;
        private Vector3 _spawnPos;
        private float _currentHp;
        private int _phase = 1;
        private float _staggerDamageAccum;
        private float _stateTimer;
        private float _jetDmgTimer;
        private float _puffTimer;
        private int _facingDir = -1;
        private int _attacksSinceReload;
        private int _attackPatternIndex;
        private bool _chainCanopyAfterJet;
        private int _canopyIgniteCount = 1;
        private bool _isTripleVolley;
        private int _bombsRemainingInVolley;
        private int _volleyTotal;
        private float _volleyTimer;
        private float _backstepVelX;
        private float _backstepCooldownUntil;
        private float _moveSpeedAbs;
        private int _playerLayer;
        private Animator _animator;
        private SpriteRenderer _sprite;
        private Collider2D _col;
        private Vector3 _visualOrigin;
        private Color _baseColor = Color.white;
        private Coroutine _hitFlashRoutine;
        private Coroutine _victoryRoutine;
        private GameObject _jetRig;
        private SpriteRenderer[] _jetFlames;
        private GameObject _phase3EdgeFiresRoot;
        private LineRenderer _telegraphLine;
        private Vector2 _lockedBombVelocity;

        private static readonly Color TelegraphAmber = new Color(1f, 0.847f, 0.459f, 1f);
        private static readonly Color CanopyMagenta = new Color(1f, 0.42f, 0.17f, 1f);
        private static readonly Color ReloadGray = new Color(0.68f, 0.72f, 0.76f, 1f);
        private static readonly Color StaggerGold = new Color(1f, 0.90f, 0.50f, 1f);
        private static readonly Color OverheatTint = new Color(1f, 0.72f, 0.54f, 1f);
        private static readonly Color JetTelegraphLineColor = new Color(1f, 0.36f, 0.16f, 0.85f);
        private static readonly Color BombTelegraphLineColor = new Color(1f, 0.52f, 0.18f, 0.85f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveInstance = null;
        }

        public static void ResetActiveEncounterIfNotDefeated()
        {
            if (ActiveInstance != null && !ActiveInstance.IsDefeated)
            {
                ActiveInstance.ResetEncounter();
            }
        }

        private void Awake()
        {
            ActiveInstance = this;
            _spawnPos = transform.position;
            _currentHp = maxHp;
            _animator = GetComponentInChildren<Animator>();
            _sprite = GetComponentInChildren<SpriteRenderer>();
            _col = GetComponent<Collider2D>();
            if (_sprite != null)
            {
                _baseColor = _sprite.color;
                _visualOrigin = _sprite.transform.localPosition;
            }
            _playerLayer = LayerMask.NameToLayer("PlayerBody");

            BuildAerosolJetRig();
            BuildTelegraphLine();
            if (entryGate != null) entryGate.SetActive(false);
            if (bossHudRoot != null) bossHudRoot.SetActive(false);
            if (bossNameText != null) bossNameText.text = "MANDOR KALENG API";
            BgmManager.StopBossThemeToChase();
        }

        private void OnDisable()
        {
            HideTelegraphLine();
        }

        private void OnDestroy()
        {
            if (ActiveInstance == this) ActiveInstance = null;
        }

        private void BuildTelegraphLine()
        {
            var lineObj = new GameObject("BossTelegraph_Line");
            lineObj.transform.SetParent(transform, false);
            _telegraphLine = lineObj.AddComponent<LineRenderer>();
            _telegraphLine.useWorldSpace = true;
            _telegraphLine.sortingOrder = 11;
            _telegraphLine.material = new Material(Shader.Find("Sprites/Default"));
            _telegraphLine.enabled = false;
        }

        private void HideTelegraphLine()
        {
            if (_telegraphLine != null) _telegraphLine.enabled = false;
        }

        private void BuildAerosolJetRig()
        {
            _jetRig = new GameObject("AerosolJet_Rig");
            _jetRig.transform.SetParent(transform, false);
            bool hasJetAnim = jetAnimFrames != null && jetAnimFrames.Length > 0;
            if (hasJetAnim)
            {
                _jetFlames = new SpriteRenderer[1];
                var f = new GameObject("JetFlame_Main");
                f.transform.SetParent(_jetRig.transform, false);
                f.transform.localPosition = new Vector3(1.88f, 3.98f, 0f);
                f.transform.localScale = Vector3.one;
                var sr = f.AddComponent<SpriteRenderer>();
                sr.sprite = jetAnimFrames[0];
                sr.sortingOrder = 8;
                sr.color = Color.white;
                _jetFlames[0] = sr;
            }
            else
            {
                _jetFlames = new SpriteRenderer[5];
                for (int i = 0; i < 5; i++)
                {
                    var f = new GameObject($"JetFlame_{i}");
                    f.transform.SetParent(_jetRig.transform, false);
                    f.transform.localPosition = new Vector3((i + 1) * 1.75f, 2.15f, 0f);
                    f.transform.localScale = new Vector3(1.55f + i * 0.18f, 1.45f + i * 0.2f, 1f);
                    var sr = f.AddComponent<SpriteRenderer>();
                    sr.sprite = firePoolSprite != null ? firePoolSprite : jetGlowSprite;
                    sr.sortingOrder = 11;
                    sr.color = new Color(1f, 0.65f, 0.25f, 0.95f);
                    _jetFlames[i] = sr;
                }
            }
            _jetRig.SetActive(false);
        }

        public void ResetEncounter()
        {
            if (_hitFlashRoutine != null) { StopCoroutine(_hitFlashRoutine); _hitFlashRoutine = null; }
            if (_victoryRoutine != null) { StopCoroutine(_victoryRoutine); _victoryRoutine = null; }

            _state = State.Dormant;
            _currentHp = maxHp;
            _phase = 1;
            _staggerDamageAccum = 0f;
            _chainCanopyAfterJet = false;
            _canopyIgniteCount = 1;
            _isTripleVolley = false;
            _bombsRemainingInVolley = 0;
            _backstepCooldownUntil = 0f;
            transform.position = _spawnPos;
            _attacksSinceReload = 0;
            _attackPatternIndex = 0;
            _facingDir = -1;
            ApplyFacing();

            if (_col != null) _col.enabled = true;
            if (_sprite != null)
            {
                _sprite.transform.localPosition = _visualOrigin;
                _sprite.transform.localRotation = Quaternion.identity;
                _sprite.color = _baseColor;
            }
            if (_jetRig != null) _jetRig.SetActive(false);
            HideTelegraphLine();
            if (_phase3EdgeFiresRoot != null) _phase3EdgeFiresRoot.SetActive(false);
            ClearArenaProjectilesAndPools();
            if (entryGate != null) entryGate.SetActive(false);
            if (bossHudRoot != null) bossHudRoot.SetActive(false);
            if (bossNameText != null) bossNameText.text = "MANDOR KALENG API";
            BgmManager.StopBossThemeToChase();
            if (_animator != null)
            {
                _animator.SetBool("IsDefeated", false);
                _animator.Rebind();
                _animator.Update(0f);
            }
            _moveSpeedAbs = 0f;
            SyncBossHpBar();
            SyncAnimator();
        }

        private void Update()
        {
            if (_state == State.Defeated)
            {
                SyncAnimator();
                return;
            }

            if (_state != State.IdleMove) _moveSpeedAbs = 0f;

            switch (_state)
            {
                case State.Dormant:
                    if (playerTransform != null && playerTransform.position.x >= activateAtX)
                    {
                        StartEncounter();
                    }
                    break;
                case State.IdleMove:
                    UpdateIdleMove();
                    break;
                case State.PhaseRoar:
                    UpdatePhaseRoar();
                    break;
                case State.FlameBackstep:
                    UpdateFlameBackstep();
                    break;
                case State.AerosolJetTelegraph:
                case State.WalkJetSweepTelegraph:
                    UpdateJetTelegraph(_state == State.WalkJetSweepTelegraph);
                    break;
                case State.AerosolJetActive:
                case State.WalkJetSweepActive:
                    UpdateJetActive(_state == State.WalkJetSweepActive);
                    break;
                case State.AerosolBombTelegraph:
                    UpdateBombTelegraph();
                    break;
                case State.AerosolBombThrow:
                    UpdateBombThrow();
                    break;
                case State.CanopySweepTelegraph:
                    UpdateCanopyTelegraph();
                    break;
                case State.ReloadCan:
                case State.Staggered:
                    UpdatePunishWindow();
                    break;
            }

            if (_phase >= 3
                && _hitFlashRoutine == null
                && _sprite != null
                && (_state == State.IdleMove || _state == State.FlameBackstep || _state == State.AerosolBombThrow))
            {
                float heat = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
                _sprite.color = Color.Lerp(_baseColor, OverheatTint, heat * 0.55f);
            }

            SyncAnimator();
        }

        private float EffectiveMinX() => _phase >= 3 ? arenaMinX + 3.4f : arenaMinX;
        private float EffectiveMaxX() => _phase >= 3 ? arenaMaxX - 3.4f : arenaMaxX;

        private void StartEncounter()
        {
            _state = State.IdleMove;
            _stateTimer = 0.70f;
            _attacksSinceReload = 0;
            _phase = 1;
            _staggerDamageAccum = 0f;
            if (bossNameText != null) bossNameText.text = "MANDOR KALENG API";
            BgmManager.StopBossThemeToChase();
            if (entryGate != null) entryGate.SetActive(true);
            if (bossHudRoot != null) bossHudRoot.SetActive(true);
            SyncBossHpBar();
            OnEncounterStarted?.Invoke();
            BgmManager.PlayBossTheme();
            GameJuice.Play(SfxId.BossIntro, 0.90f, 0.01f);
        }

        private void UpdateIdleMove()
        {
            FacePlayer();
            _moveSpeedAbs = 0f;
            float speedMul = _phase >= 3 ? 1.25f : (_phase == 2 ? 1.12f : 1.0f);
            if (playerTransform != null)
            {
                float distX = Mathf.Abs(playerTransform.position.x - transform.position.x);
                if (distX > 6.5f)
                {
                    float nextX = Mathf.Clamp(transform.position.x + _facingDir * moveSpeed * speedMul * Time.deltaTime, EffectiveMinX(), EffectiveMaxX());
                    if (Mathf.Abs(nextX - transform.position.x) > 0.0001f) _moveSpeedAbs = moveSpeed * speedMul;
                    transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                }
                else if (distX < 3.4f)
                {
                    if (Time.time >= _backstepCooldownUntil)
                    {
                        EnterFlameBackstep();
                        return;
                    }
                    float nextX = Mathf.Clamp(transform.position.x - _facingDir * (moveSpeed * 0.7f * speedMul) * Time.deltaTime, EffectiveMinX(), EffectiveMaxX());
                    if (Mathf.Abs(nextX - transform.position.x) > 0.0001f) _moveSpeedAbs = moveSpeed * 0.7f * speedMul;
                    transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                }
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                ChooseNextAttack();
            }
        }

        private void EnterFlameBackstep()
        {
            FacePlayer();
            _backstepCooldownUntil = Time.time + 4.2f;
            _state = State.FlameBackstep;
            _stateTimer = 0.36f;
            _puffTimer = 0f;

            float escapeDir = -_facingDir;
            float spaceLeft = transform.position.x - EffectiveMinX();
            float spaceRight = EffectiveMaxX() - transform.position.x;
            if ((escapeDir < 0f && spaceLeft < 3.0f) || (escapeDir > 0f && spaceRight < 3.0f))
            {
                escapeDir = spaceRight >= spaceLeft ? 1f : -1f;
            }
            _backstepVelX = escapeDir * 15.5f;
            GameJuice.Play(SfxId.BossBackstep, 0.80f, 0.02f);
            GameJuice.Burst(transform.position + Vector3.up * 0.6f, CanopyMagenta, 10, 4.5f, 0.14f);
        }

        private void UpdateFlameBackstep()
        {
            _stateTimer -= Time.deltaTime;
            float nextX = Mathf.Clamp(transform.position.x + _backstepVelX * Time.deltaTime, EffectiveMinX(), EffectiveMaxX());
            transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
            _moveSpeedAbs = Mathf.Abs(_backstepVelX);

            _puffTimer -= Time.deltaTime;
            if (_puffTimer <= 0f)
            {
                _puffTimer = 0.08f;
                GameJuice.Burst(transform.position + Vector3.up * 0.8f, CanopyMagenta, 4, 3.2f, 0.14f);
            }

            if (_stateTimer <= 0f)
            {
                FacePlayer();
                _moveSpeedAbs = 0f;
                _state = State.IdleMove;
                _stateTimer = 0.28f;
            }
        }

        private void ChooseNextAttack()
        {
            if (_attacksSinceReload >= 3)
            {
                _attacksSinceReload = 0;
                float reloadDur = _phase >= 3 ? 2.2f : (_phase == 2 ? 1.7f : 1.8f);
                EnterReloadCan(reloadDur);
                return;
            }

            FacePlayer();
            _attacksSinceReload++;
            int pat = _attackPatternIndex++;

            if (_phase == 1)
            {
                if (pat % 2 == 0)
                {
                    StartJetAttack(isWalkSweep: false, durationTelegraph: 0.65f);
                }
                else
                {
                    StartBombAttack(isTripleVolley: false, durationTelegraph: 0.58f);
                }
                return;
            }

            if (_phase == 2)
            {
                int slot = pat % 3;
                if (slot == 0)
                {
                    StartJetAttack(isWalkSweep: true, durationTelegraph: 0.55f);
                }
                else if (slot == 1)
                {
                    StartBombAttack(isTripleVolley: false, durationTelegraph: 0.52f);
                }
                else
                {
                    StartCanopySweep(igniteCount: 1, durationTelegraph: 0.65f);
                }
                return;
            }

            // Phase 3 (Overheat): Combo Walk-Jet -> Canopy Sweep, Triple Bomb Volley (with Shiny Parry Can), Fast AerosolJet
            int p3Slot = pat % 3;
            if (p3Slot == 0)
            {
                _chainCanopyAfterJet = arenaBranches != null && arenaBranches.Length > 0;
                StartJetAttack(isWalkSweep: true, durationTelegraph: 0.48f);
            }
            else if (p3Slot == 1)
            {
                StartBombAttack(isTripleVolley: true, durationTelegraph: 0.48f);
            }
            else
            {
                StartJetAttack(isWalkSweep: false, durationTelegraph: 0.46f);
            }
        }

        private void StartJetAttack(bool isWalkSweep, float durationTelegraph)
        {
            FacePlayer();
            _state = isWalkSweep ? State.WalkJetSweepTelegraph : State.AerosolJetTelegraph;
            _stateTimer = durationTelegraph;
            UpdateJetTelegraphLine();
            GameJuice.Play(SfxId.BossJetCharge, 0.85f, 0.02f);
        }

        private void StartBombAttack(bool isTripleVolley, float durationTelegraph)
        {
            FacePlayer();
            _isTripleVolley = isTripleVolley;
            _state = State.AerosolBombTelegraph;
            _stateTimer = durationTelegraph;
            _lockedBombVelocity = ComputeBombVelocity(GetBombOrigin(), 0f);
            UpdateBombTelegraphArc();
            GameJuice.Play(SfxId.BossCanAlert, 0.84f, 0.02f);
        }

        private void StartCanopySweep(int igniteCount, float durationTelegraph)
        {
            if (arenaBranches == null || arenaBranches.Length == 0)
            {
                StartBombAttack(_phase >= 3, 0.50f);
                return;
            }
            _canopyIgniteCount = igniteCount;
            _state = State.CanopySweepTelegraph;
            _stateTimer = durationTelegraph;
            GameJuice.Play(SfxId.BossJetCharge, 0.85f, 0.02f);
        }

        private void UpdateJetTelegraph(bool isWalkSweep)
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > AimLockBeforeFire)
            {
                FacePlayer();
            }
            UpdateJetTelegraphLine();
            if (_sprite != null && _hitFlashRoutine == null)
            {
                _sprite.color = isWalkSweep ? CanopyMagenta : TelegraphAmber;
                _sprite.transform.localPosition = _visualOrigin + new Vector3(Mathf.Sin(Time.time * 60f) * 0.05f, 0f, 0f);
            }
            if (_stateTimer <= 0f)
            {
                HideTelegraphLine();
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                _state = isWalkSweep ? State.WalkJetSweepActive : State.AerosolJetActive;
                _stateTimer = isWalkSweep ? (_phase >= 3 ? 1.15f : 1.25f) : (_phase >= 3 ? 0.78f : 0.90f);
                _jetDmgTimer = 0f;
                if (_jetRig != null)
                {
                    _jetRig.transform.localScale = new Vector3(_facingDir, 1f, 1f);
                    _jetRig.SetActive(true);
                }
                GameJuice.Play(SfxId.BossJetBlast, 0.88f, 0.02f);
            }
        }

        private void UpdateJetActive(bool isWalkSweep)
        {
            _stateTimer -= Time.deltaTime;
            _moveSpeedAbs = 0f;

            if (_jetFlames != null)
            {
                bool hasJetAnim = jetAnimFrames != null && jetAnimFrames.Length > 0;
                int baseFrame = hasJetAnim ? Mathf.FloorToInt(Time.time * 12f) % jetAnimFrames.Length : 0;
                if (baseFrame < 0) baseFrame += jetAnimFrames.Length;

                for (int i = 0; i < _jetFlames.Length; i++)
                {
                    if (_jetFlames[i] == null) continue;
                    if (hasJetAnim)
                    {
                        _jetFlames[i].sprite = jetAnimFrames[(baseFrame + i) % jetAnimFrames.Length];
                        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 20f + i);
                        _jetFlames[i].color = Color.Lerp(new Color(1f, 0.96f, 0.92f, 1f), Color.white, wave);
                    }
                    else
                    {
                        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f + i);
                        _jetFlames[i].color = Color.Lerp(new Color(1f, 0.45f, 0.18f, 0.9f), TelegraphAmber, wave);
                    }
                }
            }

            _jetDmgTimer -= Time.deltaTime;
            if (_jetDmgTimer <= 0f && _playerLayer >= 0)
            {
                _jetDmgTimer = 0.22f;
                Vector2 boxCenter = (Vector2)transform.position + new Vector2(_facingDir * 6.0f, 2.35f);
                Collider2D hit = Physics2D.OverlapBox(boxCenter, new Vector2(8.8f, 2.7f), 0f, 1 << _playerLayer);
                if (hit != null && hit.TryGetComponent(out PlayerHealth ph) && ph.CurrentSegments > 0)
                {
                    ph.TakeDamage(1f, new Vector2(_facingDir, 0.25f).normalized);
                    ph.ApplyBurn();
                }
            }

            if (_stateTimer <= 0f)
            {
                if (_jetRig != null) _jetRig.SetActive(false);
                _moveSpeedAbs = 0f;
                if (_chainCanopyAfterJet)
                {
                    _chainCanopyAfterJet = false;
                    StartCanopySweep(igniteCount: 2, durationTelegraph: 0.50f);
                    return;
                }
                _state = State.IdleMove;
                _stateTimer = _phase >= 3 ? 0.36f : (_phase == 2 ? 0.48f : 0.78f);
            }
        }

        private void UpdateBombTelegraph()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > AimLockBeforeFire)
            {
                FacePlayer();
                _lockedBombVelocity = ComputeBombVelocity(GetBombOrigin(), 0f);
            }
            UpdateBombTelegraphArc();
            if (_sprite != null && _hitFlashRoutine == null)
            {
                float shakeY = Mathf.Sin(Time.time * 48f) * 0.08f;
                _sprite.transform.localPosition = _visualOrigin + new Vector3(0f, shakeY, 0f);
                _sprite.color = TelegraphAmber;
            }
            if (_stateTimer <= 0f)
            {
                HideTelegraphLine();
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                _state = State.AerosolBombThrow;
                if (_isTripleVolley)
                {
                    _volleyTotal = 3;
                    _bombsRemainingInVolley = 3;
                    _volleyTimer = 0f;
                    FireSingleVolleyCan();
                }
                else
                {
                    _bombsRemainingInVolley = 0;
                    ThrowAerosolBombs(_phase >= 2 ? 2 : 1);
                    if (_animator != null) _animator.SetTrigger("Throw");
                    _stateTimer = 0.28f;
                }
            }
        }

        private void UpdateBombThrow()
        {
            if (_bombsRemainingInVolley > 0)
            {
                _volleyTimer -= Time.deltaTime;
                if (_volleyTimer <= 0f)
                {
                    FireSingleVolleyCan();
                }
                return;
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _state = State.IdleMove;
                _stateTimer = _phase >= 3 ? 0.36f : (_phase == 2 ? 0.48f : 0.68f);
            }
        }

        private void FireSingleVolleyCan()
        {
            int shotIndex = _volleyTotal - _bombsRemainingInVolley;
            _bombsRemainingInVolley--;
            _volleyTimer = 0.24f;

            float offset = shotIndex == 0 ? 0f : (shotIndex == 1 ? _facingDir * -4.6f : _facingDir * 1.4f);
            bool isShiny = _bombsRemainingInVolley == 0;
            SpawnBombTowardOffset(offset, isShiny);
            if (_animator != null) _animator.SetTrigger("Throw");
            GameJuice.Play(SfxId.EnTorchThrow, 0.72f, 0.03f);

            if (_bombsRemainingInVolley <= 0)
            {
                _stateTimer = 0.30f;
            }
        }

        private void ThrowAerosolBombs(int count)
        {
            if (aerosolBombPrefab == null || playerTransform == null) return;
            for (int i = 0; i < count; i++)
            {
                float offsetX = i == 0 ? 0f : (_facingDir * -4.0f);
                SpawnBombTowardOffset(offsetX, isShinyParryCan: false);
            }
            GameJuice.Play(SfxId.EnTorchThrow, 0.72f, 0.03f);
        }

        private Vector2 GetBombOrigin()
        {
            return (Vector2)transform.position + new Vector2(_facingDir * 1.3f, 2.9f);
        }

        private Vector2 ComputeBombVelocity(Vector2 origin, float offsetX)
        {
            if (playerTransform == null) return new Vector2(_facingDir * 7f, 6f);
            float gravity = Physics2D.gravity.y * 1.5f;
            Vector2 target = (Vector2)playerTransform.position + new Vector2(offsetX, 0.6f);
            target.x = Mathf.Clamp(target.x, EffectiveMinX() + 0.5f, EffectiveMaxX() - 0.5f);
            Vector2 delta = target - origin;
            float t = Mathf.Clamp(delta.magnitude / 10.5f, 0.65f, 1.25f);
            return new Vector2(delta.x / t, (delta.y - 0.5f * gravity * t * t) / t);
        }

        private void UpdateJetTelegraphLine()
        {
            if (_telegraphLine == null) return;
            Vector2 start = (Vector2)transform.position + new Vector2(_facingDir * 1.88f, 3.98f);
            Vector2 end = (Vector2)transform.position + new Vector2(_facingDir * 10.2f, 1.45f);

            bool locked = _stateTimer <= AimLockBeforeFire;
            Color c = locked
                ? Color.Lerp(JetTelegraphLineColor, Color.white, 0.45f + 0.35f * Mathf.Sin(Time.time * 28f))
                : JetTelegraphLineColor;

            _telegraphLine.enabled = true;
            _telegraphLine.positionCount = 2;
            _telegraphLine.startWidth = 0.10f;
            _telegraphLine.endWidth = 0.32f;
            _telegraphLine.startColor = c;
            _telegraphLine.endColor = new Color(c.r, c.g, c.b, 0.18f);
            _telegraphLine.SetPosition(0, new Vector3(start.x, start.y, 0f));
            _telegraphLine.SetPosition(1, new Vector3(end.x, end.y, 0f));
        }

        private void UpdateBombTelegraphArc()
        {
            if (_telegraphLine == null) return;
            Vector2 origin = GetBombOrigin();
            float gravity = Physics2D.gravity.y * 1.5f;
            const float previewTime = 0.72f;

            bool locked = _stateTimer <= AimLockBeforeFire;
            Color c = locked
                ? Color.Lerp(BombTelegraphLineColor, Color.white, 0.45f + 0.35f * Mathf.Sin(Time.time * 28f))
                : BombTelegraphLineColor;

            _telegraphLine.enabled = true;
            _telegraphLine.positionCount = TelegraphArcSegments;
            _telegraphLine.startWidth = 0.09f;
            _telegraphLine.endWidth = 0.03f;
            _telegraphLine.startColor = c;
            _telegraphLine.endColor = new Color(c.r, c.g, c.b, 0.15f);

            for (int i = 0; i < TelegraphArcSegments; i++)
            {
                float t = (i / (float)(TelegraphArcSegments - 1)) * previewTime;
                Vector2 pt = origin + _lockedBombVelocity * t + new Vector2(0f, 0.5f * gravity * t * t);
                _telegraphLine.SetPosition(i, new Vector3(pt.x, pt.y, 0f));
            }
        }

        private void SpawnBombTowardOffset(float offsetX, bool isShinyParryCan)
        {
            if (aerosolBombPrefab == null || playerTransform == null) return;
            Vector2 origin = GetBombOrigin();
            Vector2 vel = Mathf.Approximately(offsetX, 0f) && _lockedBombVelocity.sqrMagnitude > 0.01f
                ? _lockedBombVelocity
                : ComputeBombVelocity(origin, offsetX);

            var bombGo = Instantiate(aerosolBombPrefab, new Vector3(origin.x, origin.y, 0f), Quaternion.identity);
            if (bombGo.TryGetComponent(out AerosolBombProjectile bomb))
            {
                bomb.Initialize(vel, this, firePoolSprite, isShinyParryCan, firePoolAnimFrames);
            }
        }

        private void IgniteBestBranches(int desiredCount)
        {
            if (arenaBranches == null || arenaBranches.Length == 0) return;
            int maxIgnite = arenaBranches.Length >= 2 ? Mathf.Min(desiredCount, arenaBranches.Length - 1) : 1;
            int firstIdx = PickClosestBranchIndex(excludeIdx: -1);
            if (firstIdx >= 0 && arenaBranches[firstIdx] != null)
            {
                arenaBranches[firstIdx].IgniteFor(5.5f);
            }
            if (maxIgnite >= 2)
            {
                int secondIdx = PickClosestBranchIndex(excludeIdx: firstIdx);
                if (secondIdx >= 0 && arenaBranches[secondIdx] != null)
                {
                    arenaBranches[secondIdx].IgniteFor(5.5f);
                }
            }
        }

        private int PickClosestBranchIndex(int excludeIdx)
        {
            if (arenaBranches == null || arenaBranches.Length == 0) return -1;
            int bestIdx = -1;
            float bestDist = float.MaxValue;
            float refX = playerTransform != null ? playerTransform.position.x : transform.position.x;
            for (int i = 0; i < arenaBranches.Length; i++)
            {
                if (i == excludeIdx || arenaBranches[i] == null) continue;
                float d = Mathf.Abs(arenaBranches[i].transform.position.x - refX);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private void UpdateCanopyTelegraph()
        {
            _stateTimer -= Time.deltaTime;
            if (_sprite != null && _hitFlashRoutine == null)
            {
                _sprite.color = CanopyMagenta;
                _sprite.transform.localPosition = _visualOrigin + new Vector3(0f, 0.08f, 0f);
            }
            if (_stateTimer <= 0f)
            {
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                IgniteBestBranches(_canopyIgniteCount);
                GameJuice.Play(SfxId.BossJetBlast, 0.88f, 0.02f);
                _state = State.IdleMove;
                _stateTimer = _phase >= 3 ? 0.36f : 0.55f;
            }
        }

        private void EnterReloadCan(float duration)
        {
            if (_jetRig != null) _jetRig.SetActive(false);
            HideTelegraphLine();
            _moveSpeedAbs = 0f;
            _state = State.ReloadCan;
            _stateTimer = duration;
            _puffTimer = 0f;
        }

        public void OnParriedCanHit(float bonusDamage, bool forceFullStagger = true)
        {
            if (_state == State.Defeated || _state == State.PhaseRoar) return;
            if (_jetRig != null) _jetRig.SetActive(false);
            HideTelegraphLine();
            _chainCanopyAfterJet = false;
            _bombsRemainingInVolley = 0;
            _moveSpeedAbs = 0f;
            if (_sprite != null) _sprite.transform.localPosition = _visualOrigin;

            int prevPhase = _phase;
            TakeDamage(bonusDamage, Vector2.right);
            if (_state != State.Defeated && _state != State.PhaseRoar && _phase == prevPhase && forceFullStagger)
            {
                EnterStaggered(2.3f);
            }
        }

        private void EnterStaggered(float duration)
        {
            if (_jetRig != null) _jetRig.SetActive(false);
            HideTelegraphLine();
            _chainCanopyAfterJet = false;
            _bombsRemainingInVolley = 0;
            _moveSpeedAbs = 0f;
            _staggerDamageAccum = 0f;
            if (_sprite != null) _sprite.transform.localPosition = _visualOrigin;
            _state = State.Staggered;
            _stateTimer = duration;
            _puffTimer = 0f;
            GameJuice.Play(SfxId.BossStagger, 0.92f, 0.01f);
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D cam))
            {
                cam.Shake(0.28f, 0.16f);
            }
            StyleTracker.RecordStyle("BOSS STAGGER!", 200, "stagger");
        }

        private void UpdatePunishWindow()
        {
            _stateTimer -= Time.deltaTime;
            if (_sprite != null && _hitFlashRoutine == null)
            {
                _sprite.color = _state == State.Staggered ? StaggerGold : ReloadGray;
            }
            _puffTimer -= Time.deltaTime;
            if (_puffTimer <= 0f)
            {
                _puffTimer = 0.28f;
                GameJuice.Burst(transform.position + new Vector3(0f, 2.5f, 0f), ReloadGray, 4, 2.4f, 0.14f);
            }
            if (_stateTimer <= 0f)
            {
                if (_sprite != null && _hitFlashRoutine == null) _sprite.color = _baseColor;
                _state = State.IdleMove;
                _stateTimer = _phase >= 3 ? 0.34f : 0.45f;
            }
        }

        public void TakeDamage(float amount, Vector2 hitNormal)
        {
            if (_state == State.Defeated || _state == State.PhaseRoar) return;
            if (_state == State.Dormant) StartEncounter();

            float mul = _state == State.Staggered ? 1.35f : (_state == State.ReloadCan ? 1.25f : 1f);
            float dealt = amount * mul;
            _currentHp = Mathf.Max(0f, _currentHp - dealt);
            SyncBossHpBar();

            if (_currentHp <= 0f)
            {
                HandleDefeat();
                return;
            }

            if (_sprite != null)
            {
                if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
                _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
            }
            GameJuice.Burst(transform.position + Vector3.up * 2.5f, TelegraphAmber, 9, 5.2f, 0.14f);

            if (CheckPhaseTransition())
            {
                return;
            }

            if (_state != State.Staggered)
            {
                _staggerDamageAccum += dealt;
                if (_staggerDamageAccum >= StaggerDamageThreshold)
                {
                    EnterStaggered(2.3f);
                    return;
                }
            }

            if (_animator != null && (_state == State.IdleMove || _state == State.ReloadCan || _state == State.Staggered))
            {
                _animator.SetTrigger("Hurt");
            }
        }

        private bool CheckPhaseTransition()
        {
            float hpRatio = _currentHp / Mathf.Max(1f, maxHp);
            if (_phase < 2 && hpRatio <= 0.70f)
            {
                EnterPhaseTransition(2);
                return true;
            }
            if (_phase < 3 && hpRatio <= 0.35f)
            {
                EnterPhaseTransition(3);
                return true;
            }
            return false;
        }

        private void EnterPhaseTransition(int newPhase)
        {
            _phase = newPhase;
            _staggerDamageAccum = 0f;
            _chainCanopyAfterJet = false;
            _bombsRemainingInVolley = 0;
            _attacksSinceReload = 0;
            _moveSpeedAbs = 0f;
            if (_jetRig != null) _jetRig.SetActive(false);
            HideTelegraphLine();
            if (_sprite != null) _sprite.transform.localPosition = _visualOrigin;

            _state = State.PhaseRoar;
            _stateTimer = newPhase >= 3 ? 1.45f : 1.25f;
            _puffTimer = 0f;

            if (bossNameText != null)
            {
                bossNameText.text = newPhase >= 3 ? "MANDOR KALENG API  [OVERHEAT]" : "MANDOR KALENG API  [FASE II]";
            }

            if (newPhase >= 3)
            {
                EnsurePhase3EdgeFires();
                if (_phase3EdgeFiresRoot != null) _phase3EdgeFiresRoot.SetActive(true);
            }
            BgmManager.SetBossPhaseIntensity(newPhase);

            if (playerTransform != null)
            {
                float dist = Mathf.Abs(playerTransform.position.x - transform.position.x);
                if (dist <= 7.0f && playerTransform.TryGetComponent(out Rigidbody2D prb))
                {
                    float pushDir = playerTransform.position.x >= transform.position.x ? 1f : -1f;
                    prb.linearVelocity = new Vector2(pushDir * 11.5f, Mathf.Max(prb.linearVelocity.y, 5.5f));
                }
            }

            var ringGo = new GameObject("Boss_PhaseRoar_Ring");
            ringGo.transform.position = transform.position + Vector3.up * 2.4f;
            ringGo.AddComponent<AumanRingVfx>().Initialize(1.0f, 8.5f, 0.38f, CanopyMagenta);

            GameJuice.Play(SfxId.BossPhaseRoar, 0.95f, 0.01f);
            GameJuice.Burst(transform.position + Vector3.up * 2.4f, CanopyMagenta, 24, 8.5f, 0.24f);
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D cam))
            {
                cam.Shake(0.38f, 0.28f);
            }
            StyleTracker.RecordStyle(newPhase >= 3 ? "FASE OVERHEAT!" : "FASE II!", 150, "phase");
        }

        private void UpdatePhaseRoar()
        {
            _stateTimer -= Time.deltaTime;
            if (_sprite != null && _hitFlashRoutine == null)
            {
                _sprite.transform.localPosition = _visualOrigin + new Vector3(Mathf.Sin(Time.time * 72f) * 0.06f, 0.04f, 0f);
                _sprite.color = Color.Lerp(CanopyMagenta, TelegraphAmber, 0.5f + 0.5f * Mathf.Sin(Time.time * 24f));
            }
            _puffTimer -= Time.deltaTime;
            if (_puffTimer <= 0f)
            {
                _puffTimer = 0.22f;
                GameJuice.Burst(transform.position + Vector3.up * 2.4f, CanopyMagenta, 6, 4.2f, 0.16f);
            }
            if (_stateTimer <= 0f)
            {
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    if (_hitFlashRoutine == null) _sprite.color = _baseColor;
                }
                FacePlayer();
                _state = State.IdleMove;
                _stateTimer = 0.30f;
            }
        }

        private void EnsurePhase3EdgeFires()
        {
            bool hasFrames = firePoolAnimFrames != null && firePoolAnimFrames.Length > 0;
            Sprite basePoolSprite = hasFrames ? firePoolAnimFrames[0] : firePoolSprite;
            if (_phase3EdgeFiresRoot != null || basePoolSprite == null) return;
            _phase3EdgeFiresRoot = new GameObject("Boss_Phase3_EdgeFires");
            float[] xs = { arenaMinX + 1.4f, arenaMaxX - 1.4f };
            float yOff = hasFrames ? 0f : 0.65f;
            for (int side = 0; side < xs.Length; side++)
            {
                var wall = new GameObject(side == 0 ? "EdgeFire_Left" : "EdgeFire_Right");
                wall.transform.SetParent(_phase3EdgeFiresRoot.transform, false);
                wall.transform.position = new Vector3(xs[side], _spawnPos.y, 0f);

                for (int i = -1; i <= 1; i++)
                {
                    var fl = new GameObject($"Flame_{i}");
                    fl.transform.SetParent(wall.transform, false);
                    fl.transform.localPosition = new Vector3(i * 0.95f, yOff, 0f);
                    fl.transform.localScale = new Vector3(1.35f, 1.55f, 1f);
                    var sr = fl.AddComponent<SpriteRenderer>();
                    sr.sprite = hasFrames ? firePoolAnimFrames[(i + 1) % firePoolAnimFrames.Length] : basePoolSprite;
                    sr.sortingOrder = 5;
                    sr.flipX = i == 0;
                    sr.color = hasFrames ? Color.white : new Color(1f, 0.55f, 0.22f, 0.95f);
                }

                var col = wall.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.offset = new Vector2(0f, 1.3f);
                col.size = new Vector2(3.0f, 2.6f);

                var pool = wall.AddComponent<TimedFirePool>();
                pool.Initialize(-1f, firePoolAnimFrames);
            }
            _phase3EdgeFiresRoot.SetActive(false);
        }

        private static void ClearArenaProjectilesAndPools()
        {
            foreach (var bomb in FindObjectsByType<AerosolBombProjectile>())
            {
                if (bomb != null) Destroy(bomb.gameObject);
            }
            foreach (var pool in FindObjectsByType<TimedFirePool>())
            {
                if (pool != null && !pool.IsPermanent) Destroy(pool.gameObject);
            }
        }

        private void HandleDefeat()
        {
            _state = State.Defeated;
            _moveSpeedAbs = 0f;
            if (_jetRig != null) _jetRig.SetActive(false);
            HideTelegraphLine();
            if (_phase3EdgeFiresRoot != null) _phase3EdgeFiresRoot.SetActive(false);
            ClearArenaProjectilesAndPools();
            if (_col != null) _col.enabled = false;
            if (_hitFlashRoutine != null) { StopCoroutine(_hitFlashRoutine); _hitFlashRoutine = null; }
            if (_animator != null)
            {
                if (_sprite != null)
                {
                    _sprite.transform.localPosition = _visualOrigin;
                    _sprite.transform.localRotation = Quaternion.identity;
                    _sprite.color = _baseColor;
                }
                _animator.SetBool("IsDefeated", true);
                _animator.SetTrigger("Defeat");
                SyncAnimator();
            }
            else if (_sprite != null)
            {
                _sprite.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                _sprite.transform.localRotation = Quaternion.Euler(0f, 0f, _facingDir > 0 ? 90f : -90f);
                _sprite.color = new Color(0.55f, 0.48f, 0.48f, 0.85f);
            }
            if (entryGate != null) entryGate.SetActive(false);
            if (bossHudRoot != null) bossHudRoot.SetActive(false);

            GameJuice.Play(SfxId.BossDefeat, 0.95f, 0.01f);
            GameJuice.Burst(transform.position + Vector3.up * 2.5f, TelegraphAmber, 22, 8f, 0.22f);
            if (Camera.main != null && Camera.main.TryGetComponent(out CameraFollow2D cam))
            {
                cam.Shake(0.42f, 0.28f);
            }
            StyleTracker.RecordEnemyDefeated();
            StyleTracker.RecordStyle("BOSS KALAH!", 1000, "boss");
            OnDefeated?.Invoke();
            BgmManager.FadeOutForVictory();
            _victoryRoutine = StartCoroutine(BossVictoryDelayRoutine());
        }

        private IEnumerator BossVictoryDelayRoutine()
        {
            yield return new WaitForSeconds(1.4f);
            if (stageFlow != null) stageFlow.TriggerBossVictory();
        }

        private IEnumerator HitFlashRoutine()
        {
            if (_sprite != null) _sprite.color = new Color(1f, 0.5f, 0.4f, 1f);
            yield return new WaitForSeconds(0.08f);
            if (_sprite != null && _state != State.Defeated) _sprite.color = _baseColor;
            _hitFlashRoutine = null;
        }

        private void SyncBossHpBar()
        {
            if (bossHpFillImage != null)
            {
                bossHpFillImage.fillAmount = Mathf.Clamp01(_currentHp / Mathf.Max(1f, maxHp));
            }
            OnHealthChanged?.Invoke(_currentHp, maxHp);
        }

        private void FacePlayer()
        {
            if (playerTransform == null) return;
            _facingDir = playerTransform.position.x >= transform.position.x ? 1 : -1;
            ApplyFacing();
        }

        private void ApplyFacing()
        {
            // arsonist_boss.png / arsonist_boss_anim.png face LEFT by default; flipX = true faces RIGHT.
            if (_sprite != null) _sprite.flipX = _facingDir > 0;
        }

        private void SyncAnimator()
        {
            if (_animator == null) return;
            _animator.SetFloat("Speed", _moveSpeedAbs);
            _animator.SetBool("IsJetTelegraph", _state == State.AerosolJetTelegraph || _state == State.WalkJetSweepTelegraph);
            _animator.SetBool("IsJetActive", _state == State.AerosolJetActive || _state == State.WalkJetSweepActive);
            _animator.SetBool("IsBombWindup", _state == State.AerosolBombTelegraph);
            _animator.SetBool("IsCanopySweep", _state == State.CanopySweepTelegraph || _state == State.CanopySweepIgnite || _state == State.PhaseRoar);
            _animator.SetBool("IsReloading", _state == State.ReloadCan);
            _animator.SetBool("IsStaggered", _state == State.Staggered);
            _animator.SetBool("IsDefeated", _state == State.Defeated);
        }
    }
}
