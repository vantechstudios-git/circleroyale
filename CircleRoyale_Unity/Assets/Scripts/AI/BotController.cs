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

        private const float VisionRange = 23f;

        private void Awake()
        {
            _entity = GetComponent<CharacterEntity>();
            _aimNoiseSeed = Random.Range(0f, 100f);
            _strafeSign = Random.value < 0.5f ? 1f : -1f;
            _moveTarget = transform.position;
            _lastPosCheck = transform.position;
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
            }
        }

        private void Update()
        {
            if (_entity == null || !_entity.IsAlive) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            _thinkTimer -= Time.deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = Random.Range(0.18f, 0.30f);
                PerceiveWorld();
                DecideState();
            }

            ExecuteBehavior();
        }

        public void OnHearGunfire(Vector2 soundPos)
        {
            if (!_entity.IsAlive) return;
            _heardGunfirePos = soundPos;
            _heardGunfireTime = Time.time;
        }

        private void PerceiveWorld()
        {
            CharacterEntity previousTarget = _visibleEnemy;
            _visibleEnemy = null;
            float bestDist = VisionRange;

            var all = GameManager.Instance.AllCombatants;
            Vector2 myPos = transform.position;

            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == null || other == _entity || !other.IsAlive) continue;

                Vector2 delta = (Vector2)other.transform.position - myPos;
                float dist = delta.magnitude;
                if (dist > bestDist) continue;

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

            RaycastHit2D[] hits = Physics2D.RaycastAll(from, dir / dist, dist);
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                if (h.collider.gameObject == gameObject) continue;
                if (h.collider.CompareTag("Wall") || h.collider.CompareTag("Obstacle"))
                    return false;
            }
            return true;
        }

        private void DecideState()
        {
            var zone = GameManager.Instance.StormZone;
            bool inStorm = zone != null && !zone.IsInsideSafeZone(transform.position);
            bool urgentRotate = zone != null && !zone.IsInsideNextZone(transform.position) && (zone.IsShrinking || zone.PhaseTimer < 14f);

            bool hasUsableWeapon = HasWeaponInInventory();
            bool needsHeal = (_entity.Health < 55f || (_entity.Shield < 20f && _entity.Health < 85f)) && HasHealInInventory();

            if (inStorm)
            {
                _state = BotState.RotateToZone;
                _moveTarget = zone.TargetCenter + Random.insideUnitCircle * Mathf.Max(2f, zone.TargetRadius * 0.4f);
                return;
            }

            if (needsHeal && (_visibleEnemy == null || _entity.Health < 38f))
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

            if (_visibleEnemy != null && hasUsableWeapon)
            {
                _state = BotState.Combat;
                SelectBestWeaponForDistance(Vector2.Distance(transform.position, _visibleEnemy.transform.position));
                return;
            }

            // Recent enemy memory -> peek or flush out with grenade (Schwitzer/Normal)
            if (Time.time - _lastSeenEnemyTime < (_difficulty == BotDifficulty.Schwitzer ? 4.8f : 3.2f) && hasUsableWeapon && _entity.Health > 45f)
            {
                _state = BotState.Combat;
                _moveTarget = _lastKnownEnemyPos;
                return;
            }

            // Investigate nearby gunfire (Schwitzer actively third-parties when healthy & armed)
            float thirdPartyChance = _difficulty == BotDifficulty.Schwitzer ? 0.85f : (_difficulty == BotDifficulty.Normal ? 0.55f : 0.20f);
            if (hasUsableWeapon && Time.time - _heardGunfireTime < 4.5f && _entity.Health >= 60f && Random.value < thirdPartyChance)
            {
                _state = BotState.InvestigateSound;
                _moveTarget = _heardGunfirePos;
                return;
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
                _strafeFlipTime = Time.time + Random.Range(0.7f, 1.8f);
                _strafeSign = -_strafeSign;
            }

            switch (_state)
            {
                case BotState.Loot:
                case BotState.RotateToZone:
                case BotState.InvestigateSound:
                    TryInteractNearbyLoot();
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
                    // Deploy shield if carrying one and taking fire!
                    if (_visibleEnemy != null && TrySelectPlaceableShield())
                    {
                        SmoothAimToward((Vector2)_visibleEnemy.transform.position - myPos, 16f);
                        _entity.HandleTrigger(true, true);
                        return;
                    }

                    if (_visibleEnemy != null)
                    {
                        Vector2 away = (myPos - (Vector2)_visibleEnemy.transform.position).normalized;
                        desiredMove = SteerAroundObstacles(away);
                        sprint = !_entity.IsHealing;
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
                        Vector2 toEnemy = (Vector2)_visibleEnemy.transform.position - myPos;
                        float dist = toEnemy.magnitude;
                        Vector2 dirToEnemy = toEnemy / Mathf.Max(0.01f, dist);

                        // Humanized aim tracking + subtle jitter (zero aimbot)
                        float jitter = (Mathf.PerlinNoise(Time.time * 2.5f, _aimNoiseSeed) - 0.5f) * _jitterMax;
                        Vector2 noisyDir = Quaternion.Euler(0, 0, jitter) * dirToEnemy;
                        SmoothAimToward(noisyDir, _aimTrackSpeed);

                        // Movement: keep preferred weapon range + strafe
                        float prefMin = 4f, prefMax = 14f;
                        var w = GetActiveWeaponDef();
                        if (w != null) { prefMin = w.botPreferredMinRange; prefMax = w.botPreferredMaxRange; }

                        Vector2 strafe = new Vector2(-dirToEnemy.y, dirToEnemy.x) * _strafeSign;
                        Vector2 radial = dist < prefMin ? -dirToEnemy : (dist > prefMax ? dirToEnemy : Vector2.zero);
                        desiredMove = SteerAroundObstacles((radial * 0.7f + strafe * (_difficulty == BotDifficulty.Entspannt ? 0.45f : 0.90f)).normalized);

                        // Fire only after human reaction delay & when roughly aimed at target
                        float angleTol = _difficulty == BotDifficulty.Entspannt ? 24f : (_difficulty == BotDifficulty.Normal ? 16f : 11f);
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
                                desiredMove = SteerAroundObstacles(toLast.normalized);
                                SmoothAimToward(desiredMove, 10f);
                            }
                            _entity.HandleTrigger(false, false);
                        }
                    }
                    break;
            }

            // Anti-stuck nudge
            if (desiredMove.sqrMagnitude > 0.05f)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 1.0f)
                {
                    if (Vector2.Distance(myPos, _lastPosCheck) < 0.35f)
                    {
                        _strafeSign = -_strafeSign;
                        _moveTarget = myPos + Random.insideUnitCircle.normalized * 8f;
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
            Vector2 pos = transform.position;
            float checkDist = 1.6f;

            if (!IsBlocked(pos, desired, checkDist)) return desired;

            Vector2 left = Quaternion.Euler(0, 0, 48f * _strafeSign) * desired;
            if (!IsBlocked(pos, left, checkDist)) return left;

            Vector2 right = Quaternion.Euler(0, 0, -48f * _strafeSign) * desired;
            if (!IsBlocked(pos, right, checkDist)) return right;

            return Quaternion.Euler(0, 0, 110f * _strafeSign) * desired;
        }

        private bool IsBlocked(Vector2 origin, Vector2 dir, float dist)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, dist);
            foreach (var h in hits)
            {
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

            Collider2D[] nearby = Physics2D.OverlapCircleAll(myPos, 18f);
            foreach (var c in nearby)
            {
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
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
            Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 1.9f);
            foreach (var c in cols)
            {
                var chest = c.GetComponent<LootChest>();
                if (chest != null && !chest.IsOpened)
                {
                    chest.Open(_entity);
                    return;
                }

                var pickup = c.GetComponent<PickupItem>();
                if (pickup != null && WantsPickup(pickup))
                {
                    bool canSwap = !_entity.Inventory.HasFreeSlot() && pickup.kind == PickupKind.Weapon && IsBetterThanWorstWeapon(pickup);
                    pickup.TryPickUp(_entity, canSwap);
                }
            }
        }

        private bool WantsPickup(PickupItem p)
        {
            if (p.kind == PickupKind.Ammo) return true;
            if (p.kind == PickupKind.Heal) return _entity.Inventory.HasFreeSlot();
            if (p.kind == PickupKind.Weapon)
            {
                if (_entity.Inventory.HasFreeSlot()) return true;
                return IsBetterThanWorstWeapon(p);
            }
            return false;
        }

        private bool IsBetterThanWorstWeapon(PickupItem candidate)
        {
            int worstIdx = -1;
            int worstScore = int.MaxValue;
            for (int i = 0; i < InventorySystem.SlotCount; i++)
            {
                var s = _entity.Inventory.slots[i];
                if (s.itemType != SlotItemType.Weapon) continue;
                int sc = (int)s.rarity * 10 + (WeaponDatabase.Instance.GetWeapon(s.itemId)?.category == WeaponCategory.Pistol ? 0 : 12);
                if (sc < worstScore)
                {
                    worstScore = sc;
                    worstIdx = i;
                }
            }

            int candScore = (int)candidate.rarity * 10 + (WeaponDatabase.Instance.GetWeapon(candidate.itemId)?.category == WeaponCategory.Pistol ? 0 : 12);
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
                    var def = WeaponDatabase.Instance.GetWeapon(s.itemId);
                    if (def != null && def.category != WeaponCategory.Placeable) return true;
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
                                  (h.shieldRestore > 0f && _entity.Shield < h.maxShieldCap);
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
                float score = rangeFit + (int)s.rarity * 4f + (def.category == WeaponCategory.Melee ? -10f : 5f);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            _entity.Inventory.SelectSlot(bestIdx);
        }

        private WeaponDefinition GetActiveWeaponDef()
        {
            var s = _entity.Inventory.ActiveSlot;
            return s.itemType == SlotItemType.Weapon ? WeaponDatabase.Instance.GetWeapon(s.itemId) : null;
        }
    }
}
