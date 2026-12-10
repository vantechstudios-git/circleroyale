using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Fair, human-like AI brain. Uses Physics2D Line-of-Sight raycasts and audible gunfire radius only.
    /// Never cheats, never sees through walls, aims with realistic reaction and tracking speed.
    /// </summary>
    public class BotController : MonoBehaviour
    {
        private CharacterEntity _entity;

        private BotState _state = BotState.Loot;
        private float _thinkTimer;
        private BotDifficulty _difficulty = BotDifficulty.Normal;
        private float _skillFactor = 0.65f;
        private float _reactionMin = 0.24f;
        private float _reactionMax = 0.38f;
        private float _jitterMax = 10f;
        private float _aimTrackSpeed = 10f;
        private float _tacticalChance = 0.45f;

        // Perception & Memory (fair, non-cheating)
        private CharacterEntity _visibleEnemy;
        private Vector2 _lastKnownEnemyPos;
        private float _lastSeenEnemyTime = -99f;
        private Vector2 _heardGunfirePos;
        private float _heardGunfireTime = -99f;
        private float _nextGrenadeAttemptTime;

        // Movement & Steering
        private Vector2 _moveTarget;
        private float _strafeSign = 1f;
        private float _strafeFlipTime;
        private Vector2 _smoothAimDir = Vector2.right;
        private float _aimNoiseSeed;
        private float _reactionReadyTime;
        private Vector2 _lastPosCheck;
        private float _stuckTimer;
        private float _lootScanTimer;
        private Vector2 _cachedCoverPos;
        private float _coverSearchCooldown;
        private Vector2 _prevVisibleEnemyPos;
        private Vector2 _observedEnemyVel;
        private CharacterEntity _lastTrackedEnemy;
        private float _nextTeamAlertTime;

        private readonly RaycastHit2D[] _rayHits = new RaycastHit2D[16];
        private readonly Collider2D[] _overlapBuffer = new Collider2D[32];
        private ContactFilter2D _losFilter;
        private ContactFilter2D _solidFilter;
        private ContactFilter2D _allFilter;

        private const float NormalForwardRange = 16.5f;
        private const float ScopedForwardRange = 21.5f;
        private const float PeripheralRange = 5.5f;
        private const float ForwardFovHalfAngle = 67.5f; // 135 degree forward cone
        private const float ScopedFovHalfAngle = 27.5f;  // 55 degree scoped cone

        private void Awake()
        {
            _entity = GetComponent<CharacterEntity>();
            _aimNoiseSeed = Random.Range(0f, 100f);
            _strafeSign = Random.value < 0.5f ? 1f : -1f;
            _moveTarget = transform.position;
            _lastPosCheck = transform.position;

            _losFilter = new ContactFilter2D();
            _losFilter.NoFilter();
            _losFilter.useTriggers = true;

            _solidFilter = new ContactFilter2D();
            _solidFilter.NoFilter();
            _solidFilter.useTriggers = false;

            _allFilter = new ContactFilter2D();
            _allFilter.NoFilter();
            _allFilter.useTriggers = true;

            SetDifficulty(BotDifficulty.Normal);
        }

        public void SetDifficulty(BotDifficulty difficulty)
        {
            _difficulty = difficulty;
            switch (difficulty)
            {
                case BotDifficulty.Entspannt:
                    _skillFactor = Random.Range(0.22f, 0.42f);
                    _reactionMin = 0.44f;
                    _reactionMax = 0.70f;
                    _jitterMax = 21f;
                    _aimTrackSpeed = Random.Range(4.8f, 6.8f);
                    _tacticalChance = 0.12f;
                    break;
                case BotDifficulty.Normal:
                    _skillFactor = Random.Range(0.54f, 0.76f);
                    _reactionMin = 0.24f;
                    _reactionMax = 0.38f;
                    _jitterMax = 10.5f;
                    _aimTrackSpeed = Random.Range(8.5f, 12.0f);
                    _tacticalChance = 0.45f;
                    break;
                case BotDifficulty.Schwitzer:
                    _skillFactor = Random.Range(0.84f, 0.96f);
                    _reactionMin = 0.13f;
                    _reactionMax = 0.22f;
                    _jitterMax = 4.2f;
                    _aimTrackSpeed = Random.Range(14.0f, 18.5f);
                    _tacticalChance = 0.88f;
                    break;
                case BotDifficulty.Pro:
                    _skillFactor = Random.Range(0.95f, 1.0f);
                    _reactionMin = 0.09f;
                    _reactionMax = 0.15f;
                    _jitterMax = 1.8f;
                    _aimTrackSpeed = Random.Range(20.0f, 25.0f);
                    _tacticalChance = 0.96f;
                    break;
            }
        }

        private void Update()
        {
            if (_entity == null || !_entity.IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (_entity.IsDowned)
            {
                // Crawl slowly toward nearest alive teammate
                var mate = FindNearestTeammate(wantDowned: false, maxDist: 45f);
                Vector2 crawlDir = mate != null ? ((Vector2)mate.transform.position - (Vector2)transform.position).normalized : Vector2.zero;
                _entity.Move(crawlDir, false);
                return;
            }

            _thinkTimer -= Time.deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = _difficulty == BotDifficulty.Pro
                    ? Random.Range(0.10f, 0.16f)
                    : Random.Range(0.18f, 0.30f);
                PerceiveWorld();
                DecideState();
            }

            if (_visibleEnemy != null && _visibleEnemy.IsAlive)
            {
                if (_lastTrackedEnemy == _visibleEnemy && Time.deltaTime > 0.0001f)
                {
                    Vector2 curPos = _visibleEnemy.transform.position;
                    Vector2 instantVel = (curPos - _prevVisibleEnemyPos) / Time.deltaTime;
                    _observedEnemyVel = Vector2.Lerp(_observedEnemyVel, Vector2.ClampMagnitude(instantVel, 10f), Time.deltaTime * 12f);
                    _prevVisibleEnemyPos = curPos;
                }
                else
                {
                    _lastTrackedEnemy = _visibleEnemy;
                    _prevVisibleEnemyPos = _visibleEnemy.transform.position;
                    _observedEnemyVel = Vector2.zero;
                }
            }
            else
            {
                _lastTrackedEnemy = null;
                _observedEnemyVel = Vector2.zero;
            }

            ExecuteBehavior();
        }

        public void OnHearGunfire(Vector2 soundPos)
        {
            if (!_entity.IsAlive) return;
            _heardGunfirePos = soundPos;
            _heardGunfireTime = Time.time;
        }

        public void OnTeamAlert(Vector2 enemyPos)
        {
            if (!_entity.IsAlive) return;
            if (_visibleEnemy == null)
            {
                _lastKnownEnemyPos = enemyPos;
                _lastSeenEnemyTime = Time.time;
                _heardGunfirePos = enemyPos;
                _heardGunfireTime = Time.time;
            }
        }

        public void OnDamagedBy(CharacterEntity attacker)
        {
            if (!_entity.IsAlive || attacker == null || !attacker.IsAlive || _entity.IsSameTeam(attacker)) return;
            _lastKnownEnemyPos = attacker.transform.position;
            _lastSeenEnemyTime = Time.time;
            _heardGunfirePos = attacker.transform.position;
            _heardGunfireTime = Time.time;
            if (Time.time > _nextTeamAlertTime)
            {
                _nextTeamAlertTime = Time.time + 1.2f;
                GameManager.Instance?.NotifyTeamAlert(_entity, attacker.transform.position);
            }

            // Turn toward the attacker if not already fighting someone in front
            if (_visibleEnemy == null)
            {
                Vector2 dirToAttacker = ((Vector2)attacker.transform.position - (Vector2)transform.position).normalized;
                if (dirToAttacker.sqrMagnitude > 0.01f)
                {
                    _smoothAimDir = dirToAttacker;
                    _entity.AimDirection = dirToAttacker;
                    _reactionReadyTime = Time.time + Random.Range(_reactionMin, _reactionMax);
                }
            }
        }

        private void PerceiveWorld()
        {
            CharacterEntity previousTarget = _visibleEnemy;
            _visibleEnemy = null;

            var activeWeapon = GetActiveWeaponDef();
            bool hasOptic = activeWeapon != null && (activeWeapon.category == WeaponCategory.SniperRifle || activeWeapon.category == WeaponCategory.DMR);
            float maxCheckRange = hasOptic ? ScopedForwardRange : NormalForwardRange;
            float bestDist = maxCheckRange;

            var all = GameManager.Instance.AllCombatants;
            Vector2 myPos = transform.position;
            Vector2 lookDir = _entity.AimDirection.sqrMagnitude > 0.01f ? _entity.AimDirection.normalized : Vector2.right;

            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == null || other == _entity || !other.IsAlive || _entity.IsSameTeam(other)) continue;

                Vector2 delta = (Vector2)other.transform.position - myPos;
                float dist = delta.magnitude;
                if (dist > bestDist) continue;

                // Directional Field-of-View check (no 360-degree omniscience at long range!)
                if (dist > PeripheralRange)
                {
                    float angle = Vector2.Angle(lookDir, delta / dist);
                    bool inNormalCone = dist <= NormalForwardRange && angle <= ForwardFovHalfAngle;
                    bool inScopedCone = hasOptic && dist <= ScopedForwardRange && angle <= ScopedFovHalfAngle;
                    if (!inNormalCone && !inScopedCone) continue;
                }

                // Strictly obey Line-of-Sight (Walls, Obstacles, Smoke Clouds, Deployable Shields)
                if (HasLineOfSight(myPos, other.transform.position))
                {
                    bestDist = dist;
                    _visibleEnemy = other;
                }
            }

            if (_visibleEnemy != null)
            {
                _lastKnownEnemyPos = _visibleEnemy.transform.position;
                _lastSeenEnemyTime = Time.time;
                if (Time.time > _nextTeamAlertTime)
                {
                    _nextTeamAlertTime = Time.time + 1.2f;
                    GameManager.Instance?.NotifyTeamAlert(_entity, _lastKnownEnemyPos);
                }
                if (previousTarget != _visibleEnemy)
                {
                    // Human reaction delay before first shot (scaled by difficulty, never instant aimbot)
                    _reactionReadyTime = Time.time + Random.Range(_reactionMin, _reactionMax);
                }
            }
        }

        private bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            Vector2 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.25f) return true;

            int hitCount = Physics2D.Raycast(from, dir / dist, _losFilter, _rayHits, dist);
            for (int i = 0; i < hitCount; i++)
            {
                var h = _rayHits[i];
                if (h.collider == null) continue;
                if (h.collider.gameObject == gameObject) continue;
                if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                    return false;
            }
            return true;
        }

        private bool IsInEnemyLineOfSight(out Vector2 threatPos)
        {
            Vector2 myPos = transform.position;
            if (_visibleEnemy != null && _visibleEnemy.IsAlive)
            {
                threatPos = _visibleEnemy.transform.position;
                if (HasLineOfSight(myPos, threatPos))
                    return true;
            }

            // Medium & Schwitzer also check recent threat position so turning their back doesn't trick them into healing in the open
            if (_difficulty != BotDifficulty.Entspannt && Time.time - _lastSeenEnemyTime < 5.5f)
            {
                float distSq = (_lastKnownEnemyPos - myPos).sqrMagnitude;
                if (distSq < 22f * 22f && HasLineOfSight(myPos, _lastKnownEnemyPos))
                {
                    threatPos = _lastKnownEnemyPos;
                    return true;
                }
            }

            threatPos = Vector2.zero;
            return false;
        }

        private bool TryFindCoverPosition(Vector2 threatPos, out Vector2 coverPos)
        {
            Vector2 myPos = transform.position;
            int count = Physics2D.OverlapCircle(myPos, 11f, _solidFilter, _overlapBuffer);
            float bestScore = float.MaxValue;
            Vector2 bestPos = Vector2.zero;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                var col = _overlapBuffer[i];
                if (col == null || col.isTrigger || col.gameObject == gameObject) continue;
                if (!col.CompareTag("Wall") && !col.CompareTag("Obstacle")) continue;

                Vector2 colCenter = col.bounds.center;
                Vector2 fromThreat = (colCenter - threatPos);
                if (fromThreat.sqrMagnitude < 0.1f) continue;

                float offset = Mathf.Max(col.bounds.extents.x, col.bounds.extents.y) + 1.05f;
                Vector2 candidate = colCenter + fromThreat.normalized * offset;

                if (!HasLineOfSight(candidate, threatPos))
                {
                    float d = (candidate - myPos).sqrMagnitude;
                    if (d < bestScore)
                    {
                        bestScore = d;
                        bestPos = candidate;
                        found = true;
                    }
                }
            }

            coverPos = bestPos;
            return found;
        }

        private void DecideState()
        {
            var zone = GameManager.Instance.StormZone;
            bool inStorm = zone != null && !zone.IsInsideSafeZone(transform.position);
            bool urgentRotate = zone != null && !zone.IsInsideNextZone(transform.position) && (zone.IsShrinking || zone.PhaseTimer < 14f);

            bool hasUsableWeapon = HasWeaponInInventory();
            bool outOfCombat = _visibleEnemy == null && (Time.time - _lastSeenEnemyTime > 4.0f);
            bool needsHeal = HasHealInInventory() && (
                _entity.Health < 55f ||
                (_entity.Shield < 20f && _entity.Health < 85f) ||
                (_difficulty != BotDifficulty.Entspannt && outOfCombat && (_entity.Health < 85f || _entity.Shield < 75f))
            );

            if (inStorm)
            {
                if (_entity.IsHealing && _difficulty != BotDifficulty.Entspannt)
                    _entity.CancelActiveAction();
                _state = BotState.RotateToZone;
                _moveTarget = zone.TargetCenter + Random.insideUnitCircle * Mathf.Max(2f, zone.TargetRadius * 0.4f);
                return;
            }

            if (needsHeal && (_visibleEnemy == null || _entity.Health < 45f || (_entity.Health + _entity.Shield < 65f && (_difficulty == BotDifficulty.Schwitzer || _difficulty == BotDifficulty.Pro))))
            {
                _state = BotState.SeekCoverAndHeal;
                return;
            }

            if (urgentRotate && _visibleEnemy == null)
            {
                _state = BotState.RotateToZone;
                _moveTarget = zone.TargetCenter + Random.insideUnitCircle * Mathf.Max(2f, zone.TargetRadius * 0.55f);
                return;
            }

            if (_visibleEnemy != null)
            {
                float enemyDist = Vector2.Distance(transform.position, _visibleEnemy.transform.position);
                if (hasUsableWeapon)
                {
                    _state = BotState.Combat;
                    SelectBestWeaponForDistance(enemyDist);
                    return;
                }
                // Only use default knife in an extreme close-range emergency!
                if (enemyDist < 2.8f && FindDefaultKnifeSlot() >= 0)
                {
                    _state = BotState.Combat;
                    _entity.Inventory.SelectSlot(FindDefaultKnifeSlot());
                    return;
                }
                // Otherwise don't charge with a knife: loot a real gun or evade!
                _state = BotState.Loot;
                PickLootOrExploreTarget();
                return;
            }

            // Recent enemy memory -> peek or flush out with grenade (Ranked/Schwitzer/Normal)
            float memTime = _difficulty == BotDifficulty.Pro ? 6.5f : (_difficulty == BotDifficulty.Schwitzer ? 4.8f : 3.2f);
            if (Time.time - _lastSeenEnemyTime < memTime && hasUsableWeapon && _entity.Health > 45f)
            {
                _state = BotState.Combat;
                _moveTarget = _lastKnownEnemyPos;
                return;
            }

            // Investigate nearby gunfire (Ranked & Schwitzer actively third-party when healthy & armed)
            float thirdPartyChance = _difficulty == BotDifficulty.Pro ? 0.95f : (_difficulty == BotDifficulty.Schwitzer ? 0.85f : (_difficulty == BotDifficulty.Normal ? 0.55f : 0.20f));
            if (hasUsableWeapon && Time.time - _heardGunfireTime < 4.5f && _entity.Health >= 60f && Random.value < thirdPartyChance)
            {
                _state = BotState.InvestigateSound;
                _moveTarget = _heardGunfirePos;
                return;
            }

            // Revive downed teammate if safe (no visible enemy)
            if (_visibleEnemy == null)
            {
                var downedMate = FindNearestTeammate(wantDowned: true, maxDist: 18f);
                if (downedMate != null)
                {
                    float d = Vector2.Distance(transform.position, downedMate.transform.position);
                    if (d <= 2.0f)
                    {
                        _entity.Move(Vector2.zero, false);
                        downedMate.AddReviveProgress(Time.deltaTime / 3.5f);
                        return;
                    }
                    _state = BotState.RotateToZone;
                    _moveTarget = downedMate.transform.position;
                    return;
                }
            }

            // Follow the Leader (player's AI teammates stay in formation around the human player)
            var leader = GameManager.Instance.LocalPlayer;
            if (leader != null && leader.IsAlive && _entity.IsSameTeam(leader))
            {
                float distToLeader = Vector2.Distance(transform.position, leader.transform.position);
                if (distToLeader > 11.5f)
                {
                    _state = BotState.RotateToZone;
                    _moveTarget = (Vector2)leader.transform.position + new Vector2(Mathf.Cos(_aimNoiseSeed), Mathf.Sin(_aimNoiseSeed)) * 3.8f;
                    return;
                }
            }

            _state = BotState.Loot;
            PickLootOrExploreTarget();
        }

        private void ExecuteBehavior()
        {
            Vector2 myPos = transform.position;
            Vector2 desiredMove = Vector2.zero;
            bool sprint = false;

            if (Time.time > _strafeFlipTime)
            {
                _strafeFlipTime = _difficulty == BotDifficulty.Pro
                    ? Time.time + Random.Range(0.35f, 0.85f)
                    : Time.time + Random.Range(0.7f, 1.8f);
                _strafeSign = -_strafeSign;
            }

            switch (_state)
            {
                case BotState.Loot:
                case BotState.RotateToZone:
                case BotState.InvestigateSound:
                    _lootScanTimer -= Time.deltaTime;
                    if (_lootScanTimer <= 0f)
                    {
                        _lootScanTimer = 0.20f;
                        TryInteractNearbyLoot();
                    }
                    Vector2 toTarget = _moveTarget - myPos;
                    if (toTarget.magnitude > 0.8f)
                    {
                        desiredMove = SteerAroundObstacles(toTarget.normalized);
                        sprint = _state == BotState.RotateToZone;
                    }
                    else if (_state == BotState.Loot)
                    {
                        PickLootOrExploreTarget();
                    }

                    if (desiredMove.sqrMagnitude > 0.01f)
                        SmoothAimToward(desiredMove, 8f);
                    _entity.HandleTrigger(false, false);
                    break;

                case BotState.SeekCoverAndHeal:
                    Vector2 threatPos = Vector2.zero;
                    bool inThreatLos = false;
                    if (_difficulty != BotDifficulty.Entspannt)
                    {
                        inThreatLos = IsInEnemyLineOfSight(out threatPos);
                    }
                    else if (_visibleEnemy != null && HasLineOfSight(myPos, _visibleEnemy.transform.position))
                    {
                        threatPos = _visibleEnemy.transform.position;
                        inThreatLos = true;
                    }

                    if (inThreatLos)
                    {
                        // Never keep healing while exposed in an enemy's line of sight!
                        if (_entity.IsHealing && _difficulty != BotDifficulty.Entspannt)
                            _entity.CancelActiveAction();

                        // Deploy shield if carrying one and taking fire!
                        if (Random.value < _tacticalChance && TrySelectPlaceableShield())
                        {
                            SmoothAimToward(threatPos - myPos, 16f);
                            _entity.HandleTrigger(true, true);
                            return;
                        }

                        if (_difficulty != BotDifficulty.Entspannt)
                        {
                            if (Time.time > _coverSearchCooldown)
                            {
                                _coverSearchCooldown = Time.time + 0.45f;
                                if (!TryFindCoverPosition(threatPos, out _cachedCoverPos))
                                    _cachedCoverPos = myPos + (myPos - threatPos).normalized * 8f;
                            }
                            Vector2 toCover = _cachedCoverPos - myPos;
                            if (toCover.sqrMagnitude > 0.35f)
                            {
                                desiredMove = SteerAroundObstacles(toCover.normalized);
                                sprint = true;
                            }
                        }
                        else
                        {
                            Vector2 away = (myPos - threatPos).normalized;
                            desiredMove = SteerAroundObstacles(away);
                            sprint = true;
                        }
                    }
                    else if (!_entity.IsHealing)
                    {
                        if (SelectBestHealSlot())
                            _entity.TryStartHeal();
                    }
                    break;

                case BotState.Combat:
                    if (_visibleEnemy != null)
                    {
                        var w = GetActiveWeaponDef();
                        Vector2 enemyPos = _visibleEnemy.transform.position;
                        float dist = Vector2.Distance(myPos, enemyPos);

                        // Ranked bots lead projectiles based on observed enemy velocity (zero cheats!)
                        Vector2 aimPoint = enemyPos;
                        if (_difficulty == BotDifficulty.Pro && w != null && w.projectileSpeed > 5f && dist > 2.5f)
                        {
                            float leadTime = Mathf.Clamp(dist / w.projectileSpeed, 0f, 0.55f);
                            aimPoint += _observedEnemyVel * leadTime;
                        }

                        Vector2 toEnemy = aimPoint - myPos;
                        Vector2 dirToEnemy = toEnemy / Mathf.Max(0.01f, toEnemy.magnitude);

                        // Humanized aim tracking + subtle jitter (zero aimbot)
                        float jitter = (Mathf.PerlinNoise(Time.time * 2.5f, _aimNoiseSeed) - 0.5f) * _jitterMax;
                        Vector2 noisyDir = Quaternion.Euler(0, 0, jitter) * dirToEnemy;
                        SmoothAimToward(noisyDir, _aimTrackSpeed);

                        // Swap to a loaded secondary weapon instead of reloading in close-quarters combat!
                        var activeSlot = _entity.Inventory.ActiveSlot;
                        if (_difficulty != BotDifficulty.Entspannt && activeSlot.itemType == SlotItemType.Weapon && activeSlot.ammoInMag <= 0 && !_entity.IsReloading)
                        {
                            SelectBestWeaponForDistance(dist);
                        }

                        // Movement: keep preferred weapon range + strafe (Ranked seeks cover when reloading!)
                        float prefMin = 4f, prefMax = 14f;
                        if (w != null) { prefMin = w.botPreferredMinRange; prefMax = w.botPreferredMaxRange; }

                        Vector2 strafe = new Vector2(-dirToEnemy.y, dirToEnemy.x) * _strafeSign;
                        Vector2 radial = _entity.IsReloading && _difficulty != BotDifficulty.Entspannt
                            ? -dirToEnemy * 0.85f
                            : (dist < prefMin ? -dirToEnemy : (dist > prefMax ? dirToEnemy : Vector2.zero));

                        if (_difficulty == BotDifficulty.Pro && _entity.IsReloading && TryFindCoverPosition(enemyPos, out Vector2 reloadCover))
                        {
                            desiredMove = SteerAroundObstacles((reloadCover - myPos).normalized);
                        }
                        else
                        {
                            desiredMove = SteerAroundObstacles((radial * 0.7f + strafe * (_difficulty == BotDifficulty.Entspannt ? 0.45f : 0.90f)).normalized);
                        }

                        // Fire only after human reaction delay & when roughly aimed at target
                        float angleTol = _difficulty == BotDifficulty.Entspannt ? 24f : (_difficulty == BotDifficulty.Normal ? 16f : (_difficulty == BotDifficulty.Pro ? 8.5f : 11f));
                        bool aimedEnough = Vector2.Angle(_entity.AimDirection, dirToEnemy) < angleTol;
                        if (Time.time >= _reactionReadyTime && aimedEnough)
                        {
                            _entity.HandleTrigger(true, true);
                        }
                        else
                        {
                            _entity.HandleTrigger(false, false);
                        }
                    }
                    else
                    {
                        Vector2 toLast = _moveTarget - myPos;
                        float distLast = toLast.magnitude;
                        // Schwitzer/Normal bots tactically toss a frag grenade at last known cover!
                        if (distLast > 5f && distLast < 14f && Time.time > _nextGrenadeAttemptTime && Random.value < _tacticalChance && TrySelectFragGrenade())
                        {
                            _nextGrenadeAttemptTime = Time.time + 6.5f;
                            SmoothAimToward(toLast.normalized, 18f);
                            _entity.HandleTrigger(true, true);
                        }
                        else
                        {
                            if (distLast > 1.2f)
                            {
                                Vector2 chaseDir = toLast.normalized;
                                if (_difficulty == BotDifficulty.Schwitzer || _difficulty == BotDifficulty.Pro)
                                    chaseDir = Quaternion.Euler(0, 0, (_difficulty == BotDifficulty.Pro ? 28f : 22f) * _strafeSign) * chaseDir;
                                desiredMove = SteerAroundObstacles(chaseDir);
                                SmoothAimToward(toLast.normalized, _difficulty == BotDifficulty.Pro ? 16f : 12f);
                            }
                            _entity.HandleTrigger(false, false);
                        }
                    }
                    break;
            }

            // Anti-stuck nudge: pick an actually unblocked direction if stuck against a wall/doorframe
            if (desiredMove.sqrMagnitude > 0.05f)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 0.75f)
                {
                    if (Vector2.Distance(myPos, _lastPosCheck) < 0.35f)
                    {
                        _strafeSign = -_strafeSign;
                        Vector2 escapeDir = -desiredMove.normalized;
                        for (int k = 0; k < 8; k++)
                        {
                            float ang = k * 45f * _strafeSign;
                            Vector2 cand = Quaternion.Euler(0, 0, ang) * desiredMove.normalized;
                            if (!IsBlocked(myPos, cand, 2.2f))
                            {
                                escapeDir = cand;
                                break;
                            }
                        }
                        _moveTarget = myPos + escapeDir * 6.5f;
                    }
                    _lastPosCheck = myPos;
                    _stuckTimer = 0f;
                }
            }

            _entity.Move(desiredMove, sprint);
        }

        private void SmoothAimToward(Vector2 targetDir, float speed)
        {
            if (targetDir.sqrMagnitude < 0.001f) return;
            _smoothAimDir = Vector2.Lerp(_smoothAimDir, targetDir.normalized, Time.deltaTime * speed).normalized;
            _entity.AimDirection = _smoothAimDir;
        }

        private Vector2 SteerAroundObstacles(Vector2 desired)
        {
            if (desired.sqrMagnitude < 0.001f) return Vector2.zero;
            Vector2 pos = transform.position;
            float checkDist = 1.65f;

            if (!IsBlocked(pos, desired, checkDist)) return desired;

            float[] angles = { 32f, -32f, 64f, -64f, 96f, -96f, 130f, -130f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 cand = Quaternion.Euler(0, 0, angles[i] * _strafeSign) * desired;
                if (!IsBlocked(pos, cand, checkDist)) return cand;
            }

            return -desired;
        }

        private bool IsBlocked(Vector2 origin, Vector2 dir, float dist)
        {
            // CircleCast with 0.34f radius prevents bots from clipping doorframes & house corners
            int hitCount = Physics2D.CircleCast(origin, 0.34f, dir, _solidFilter, _rayHits, dist);
            for (int i = 0; i < hitCount; i++)
            {
                var h = _rayHits[i];
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.gameObject == gameObject) continue;
                if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                    return true;
            }
            return false;
        }

        private void PickLootOrExploreTarget()
        {
            Vector2 myPos = transform.position;
            float bestScore = float.MaxValue;
            Vector2 bestPos = myPos;
            bool foundLoot = false;

            int count = Physics2D.OverlapCircle(myPos, 18f, _allFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    if (!HasLineOfSight(myPos, chest.transform.position)) continue;
                    float d = Vector2.Distance(myPos, chest.transform.position);
                    if (d < bestScore)
                    {
                        bestScore = d;
                        bestPos = chest.transform.position;
                        foundLoot = true;
                    }
                    continue;
                }

                var p = c.GetComponent<PickupItem>();
                if (p != null && WantsPickup(p))
                {
                    if (!HasLineOfSight(myPos, p.transform.position)) continue;
                    float d = Vector2.Distance(myPos, p.transform.position) + 1.5f;
                    if (d < bestScore)
                    {
                        bestScore = d;
                        bestPos = p.transform.position;
                        foundLoot = true;
                    }
                }
            }

            if (foundLoot)
            {
                _moveTarget = bestPos;
                return;
            }

            // Explore map waypoints biased toward safe zone
            var gm = GameManager.Instance;
            if (gm != null && gm.MapGenerator != null && gm.MapGenerator.Waypoints.Count > 0)
            {
                Vector2 wp = gm.MapGenerator.Waypoints[Random.Range(0, gm.MapGenerator.Waypoints.Count)];
                if (gm.StormZone != null && gm.StormZone.IsInsideSafeZone(wp))
                    _moveTarget = wp;
                else
                    _moveTarget = (gm.StormZone != null ? gm.StormZone.TargetCenter : Vector2.zero) + Random.insideUnitCircle * 18f;
            }
        }

        private void TryInteractNearbyLoot()
        {
            int count = Physics2D.OverlapCircle(transform.position, 1.9f, _allFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    chest.Open(_entity);
                    return;
                }

                var pickup = c.GetComponent<PickupItem>();
                if (pickup != null && WantsPickup(pickup))
                {
                    if (pickup.kind == PickupKind.Heal && !_entity.Inventory.HasFreeSlot() && !CanStackHeal(pickup))
                    {
                        int knifeSlot = FindDefaultKnifeSlot();
                        if (knifeSlot >= 0)
                            _entity.Inventory.DropSlot(knifeSlot, transform.position);
                    }

                    bool canSwap = !_entity.Inventory.HasFreeSlot() && pickup.kind == PickupKind.Weapon && IsBetterThanWorstWeapon(pickup);
                    pickup.TryPickUp(_entity, canSwap);
                }
            }
        }

        private int FindDefaultKnifeSlot()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon && s.itemId == "melee_knife")
                    return i;
            }
            return -1;
        }

        private bool CanStackHeal(PickupItem p)
        {
            var heal = WeaponDatabase.Instance.GetHeal(p.itemId);
            if (heal == null) return false;
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Heal && s.itemId == p.itemId && s.stackCount < heal.maxStackCount)
                    return true;
            }
            return false;
        }

        private bool WantsPickup(PickupItem p)
        {
            if (p.kind == PickupKind.Ammo) return true;
            if (p.kind == PickupKind.Heal)
                return _entity.Inventory.HasFreeSlot() || CanStackHeal(p) || FindDefaultKnifeSlot() >= 0;
            if (p.kind == PickupKind.Weapon)
            {
                if (p.itemId == "melee_knife") return false;
                if (_entity.Inventory.HasFreeSlot()) return true;
                return IsBetterThanWorstWeapon(p);
            }
            return false;
        }

        private bool IsBetterThanWorstWeapon(PickupItem candidate)
        {
            if (candidate.itemId == "melee_knife") return false;
            int worstIdx = -1;
            int worstScore = int.MaxValue;
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType != SlotItemType.Weapon) continue;
                int sc;
                if (s.itemId == "melee_knife")
                {
                    sc = -100; // Always discard default starter knife when a slot is needed
                }
                else
                {
                    var wDef = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    sc = (int)s.rarity * 10 + (wDef != null && wDef.category == WeaponCategory.Pistol ? 0 : 12);
                }
                if (sc < worstScore)
                {
                    worstScore = sc;
                    worstIdx = i;
                }
            }

            var candDef = WeaponDatabase.Instance.GetWeapon(candidate.itemId);
            int candScore = (int)candidate.rarity * 10 + (candDef != null && candDef.category == WeaponCategory.Pistol ? 0 : 12);
            if (worstIdx >= 0 && candScore > worstScore)
            {
                _entity.Inventory.SelectSlot(worstIdx);
                return true;
            }
            return false;
        }

        private bool HasWeaponInInventory()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon)
                {
                    if (s.itemId == "melee_knife") continue; // Knife is last-resort emergency only
                    var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (def == null || def.category == WeaponCategory.Placeable) continue;
                    if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable &&
                        s.ammoInMag <= 0 && _entity.Inventory.GetAmmoReserve(def.ammoType) <= 0)
                        continue;
                    return true;
                }
            }
            return false;
        }

        private bool HasHealInInventory()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Heal && s.stackCount > 0)
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    if (h == null) continue;
                    if (h.healthRestore > 0f && _entity.Health < h.maxHealthCap) return true;
                    if (h.shieldRestore > 0f && _entity.Shield < h.maxShieldCap) return true;
                    if (h.overshieldGrant > 0f && _entity.Overshield < h.overshieldGrant * 0.5f) return true;
                }
            }
            return false;
        }

        private bool SelectBestHealSlot()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Heal && s.stackCount > 0)
                {
                    var h = WeaponDatabase.Instance.GetHeal(s.itemId);
                    if (h == null) continue;
                    bool useful = (h.healthRestore > 0f && _entity.Health < h.maxHealthCap) ||
                                  (h.shieldRestore > 0f && _entity.Shield < h.maxShieldCap) ||
                                  (h.overshieldGrant > 0f && _entity.Overshield < h.overshieldGrant * 0.5f);
                    if (useful)
                    {
                        _entity.Inventory.SelectSlot(i);
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TrySelectPlaceableShield()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon && s.stackCount > 0)
                {
                    var w = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (w != null && w.category == WeaponCategory.Placeable)
                    {
                        _entity.Inventory.SelectSlot(i);
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TrySelectFragGrenade()
        {
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType == SlotItemType.Weapon && s.stackCount > 0)
                {
                    var w = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (w != null && w.category == WeaponCategory.Grenade && w.grenadeEffect == GrenadeEffectType.FragExplosion)
                    {
                        _entity.Inventory.SelectSlot(i);
                        return true;
                    }
                }
            }
            return false;
        }

        private void SelectBestWeaponForDistance(float dist)
        {
            int bestIdx = _entity.Inventory.activeSlotIndex;
            float bestScore = -999f;

            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType != SlotItemType.Weapon) continue;
                var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                if (def == null || def.category == WeaponCategory.Placeable) continue;
                if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable && s.ammoInMag <= 0 && _entity.Inventory.GetAmmoReserve(def.ammoType) <= 0)
                    continue;

                float rangeFit = (dist >= def.botPreferredMinRange && dist <= def.botPreferredMaxRange) ? 25f : -Mathf.Abs(dist - (def.botPreferredMinRange + def.botPreferredMaxRange) * 0.5f);
                float knifePenalty = s.itemId == "melee_knife" ? -500f : (def.category == WeaponCategory.Melee ? -10f : 5f);
                float score = rangeFit + (int)s.rarity * 4f + knifePenalty;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            _entity.Inventory.SelectSlot(bestIdx);
        }

        private CharacterEntity FindNearestTeammate(bool wantDowned, float maxDist)
        {
            if (GameManager.Instance == null) return null;
            var all = GameManager.Instance.AllCombatants;
            Vector2 myPos = transform.position;
            float bestDistSq = maxDist * maxDist;
            CharacterEntity best = null;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == _entity || !c.IsAlive || !_entity.IsSameTeam(c)) continue;
                if (c.IsDowned != wantDowned) continue;
                float dSq = ((Vector2)c.transform.position - myPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = c;
                }
            }
            return best;
        }

        private WeaponDefinition GetActiveWeaponDef()
        {
            var s = _entity.Inventory.ActiveSlot;
            return s.itemType == SlotItemType.Weapon ? WeaponDatabase.Instance.GetWeapon(s.itemId) : null;
        }
    }
}
