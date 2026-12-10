using System.Collections;
using UnityEngine;

namespace CircleRoyale
{
    public class CharacterEntity : MonoBehaviour
    {
        public string PlayerName { get; private set; }
        public bool IsHumanPlayer { get; private set; }
        public int TeamId { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public bool IsDowned { get; private set; }
        public float DownedHealth { get; private set; } = 100f;
        public float ReviveProgress { get; private set; }

        public bool IsSameTeam(CharacterEntity other) => other != null && TeamId == other.TeamId;

        // 100 Health + 100 Shield + temporary Overshield
        public float Health { get; private set; } = 100f;
        public float Shield { get; private set; } = 0f;
        public float Overshield { get; private set; } = 0f;
        public float OvershieldTimeLeft { get; private set; } = 0f;
        public const float MaxHealth = 100f;
        public const float MaxShield = 100f;
        public const float MaxOvershield = 50f;

        public int Kills { get; set; }
        public float DamageDealt { get; set; }
        public Vector2 AimDirection { get; set; } = Vector2.right;

        public InventorySystem Inventory { get; private set; }
        public BotController Bot { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress { get; private set; }
        public bool IsHealing { get; private set; }
        public float HealProgress { get; private set; }
        public string ActiveHealName { get; private set; }

        private Rigidbody2D _rb;
        private SpriteRenderer _bodySr;
        private SpriteRenderer _outlineSr;
        private SpriteRenderer _shadowSr;
        private SpriteRenderer _overshieldAuraSr;
        private SpriteRenderer _handLeftSr;
        private SpriteRenderer _handRightSr;
        private SpriteRenderer _weaponSr;
        private Transform _weaponPivot;
        private GameObject _worldHpRoot;
        private Transform _hpFill;
        private Transform _shieldFill;

        private Color _baseBodyColor;
        private Vector3 _weaponBaseLocalPos = new Vector3(0.68f, -0.06f, 0f);
        private float _weaponRecoilOffset;
        private float _lastEmptyClickTime;

        private float _baseMoveSpeed = 6.2f;
        private float _nextFireTime;
        private float _spinUpProgress;
        private float _stormTickAccum;
        private Vector2 _knockbackVel;
        private Coroutine _activeActionCoroutine;
        private Coroutine _hitFlashCoroutine;
        private bool _isVisibleToLocalPlayer = true;
        private float _lastHurtHudTime;
        private float _sprintStepTimer;
        public bool IsDropping { get; private set; }

        // Creative weapon status effects (Burn DoT & Frost slow)
        private float _burnTimer;
        private float _burnDps;
        private float _burnTickAccum;
        private float _burnVfxAccum;
        private CharacterEntity _burnAttacker;
        private float _frostTimer;
        private float _frostSlowRatio;

        public void Initialize(string playerName, bool isHuman, Color bodyColor, BotDifficulty difficulty = BotDifficulty.Normal, float dropDuration = 1.05f, int teamId = 0)
        {
            PlayerName = playerName;
            IsHumanPlayer = isHuman;
            TeamId = teamId;
            IsAlive = true;
            Health = 100f;
            Shield = 0f;
            Overshield = 0f;
            OvershieldTimeLeft = 0f;
            Kills = 0;
            DamageDealt = 0f;
            _baseBodyColor = bodyColor;

            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.44f;

            Inventory = gameObject.AddComponent<InventorySystem>();
            Inventory.OnInventoryChanged += RefreshEquippedVisual;

            BuildVisuals(bodyColor);

            if (isHuman)
            {
                gameObject.AddComponent<PlayerController>();
            }
            else
            {
                Bot = gameObject.AddComponent<BotController>();
                Bot.SetDifficulty(difficulty);
            }

            StartCoroutine(DropInRoutine(dropDuration));
        }

        private IEnumerator DropInRoutine(float duration)
        {
            IsDropping = true;
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            GameObject ring = new GameObject("DropShadowRing");
            ring.transform.position = transform.position;
            var rSr = ring.AddComponent<SpriteRenderer>();
            rSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            rSr.color = IsHumanPlayer ? new Color(0.35f, 0.82f, 1f, 0.72f) : new Color(1f, 1f, 1f, 0.45f);
            rSr.sortingOrder = 6;

            float elapsed = 0f;
            Vector3 startScale = new Vector3(3.1f, 3.1f, 1f);
            Vector3 endScale = new Vector3(0.92f, 0.92f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                float ringS = Mathf.Lerp(3.3f, 0.85f, ease);
                ring.transform.localScale = new Vector3(ringS, ringS, 1f);
                if (_bodySr != null)
                {
                    Color c = _baseBodyColor;
                    c.a = Mathf.Lerp(0.30f, 1f, ease);
                    _bodySr.color = c;
                }
                yield return null;
            }

            transform.localScale = endScale;
            if (_bodySr != null)
            {
                _bodySr.color = _baseBodyColor;
            }
            if (col != null) col.enabled = true;
            Destroy(ring);
            IsDropping = false;

            // Touchdown impact sparks & sound
            Projectile.SpawnImpactSparks(transform.position, Vector2.up, IsHumanPlayer ? new Color(0.45f, 0.85f, 1f) : new Color(0.82f, 0.78f, 0.68f), IsHumanPlayer ? 10 : 5);
            if (IsHumanPlayer)
            {
                SoundLibrary.Play2D("shield_hit", 0.48f, 0.0f);
            }
        }

        private void BuildVisuals(Color bodyColor)
        {
            // Soft Ground Drop Shadow
            GameObject shadow = new GameObject("GroundShadow");
            shadow.transform.SetParent(transform);
            shadow.transform.localPosition = new Vector3(0.08f, -0.10f, 0f);
            shadow.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
            _shadowSr = shadow.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _shadowSr.color = new Color(0f, 0f, 0f, 0.40f);
            _shadowSr.sortingOrder = 7;

            // Outline ring
            GameObject outline = new GameObject("Outline");
            outline.transform.SetParent(transform);
            outline.transform.localPosition = Vector3.zero;
            outline.transform.localScale = new Vector3(1.06f, 1.06f, 1f);
            _outlineSr = outline.AddComponent<SpriteRenderer>();
            _outlineSr.sprite = ProceduralAssetFactory.CircleSprite;
            _outlineSr.color = new Color(0.08f, 0.08f, 0.10f);
            _outlineSr.sortingOrder = 8;

            // Temporary Overshield glowing ring
            GameObject ovAura = new GameObject("OvershieldAura");
            ovAura.transform.SetParent(transform);
            ovAura.transform.localPosition = Vector3.zero;
            ovAura.transform.localScale = new Vector3(1.20f, 1.20f, 1f);
            _overshieldAuraSr = ovAura.AddComponent<SpriteRenderer>();
            _overshieldAuraSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
            _overshieldAuraSr.color = new Color(0.84f, 0.42f, 1.0f, 0.78f);
            _overshieldAuraSr.sortingOrder = 10;
            _overshieldAuraSr.enabled = false;

            // Circle body
            _bodySr = gameObject.AddComponent<SpriteRenderer>();
            _bodySr.sprite = ProceduralAssetFactory.CircleSprite;
            _bodySr.color = bodyColor;
            _bodySr.sortingOrder = 9;
            transform.localScale = new Vector3(0.92f, 0.92f, 1f);

            // Weapon Pivot, Hands & Detailed Weapon Model
            GameObject pivot = new GameObject("WeaponPivot");
            pivot.transform.SetParent(transform);
            pivot.transform.localPosition = Vector3.zero;
            _weaponPivot = pivot.transform;

            _handRightSr = CreateHandObj("HandRight", bodyColor, new Vector3(0.46f, -0.22f, 0f));
            _handLeftSr = CreateHandObj("HandLeft", bodyColor, new Vector3(0.56f, 0.16f, 0f));

            GameObject wObj = new GameObject("WeaponModel");
            wObj.transform.SetParent(_weaponPivot);
            wObj.transform.localPosition = _weaponBaseLocalPos;
            _weaponSr = wObj.AddComponent<SpriteRenderer>();
            _weaponSr.sprite = ProceduralAssetFactory.SquareSprite;
            _weaponSr.sortingOrder = 10;
            _weaponSr.enabled = false;

            // Mini Overhead HP/Shield Bar for bots
            if (!IsHumanPlayer)
            {
                _worldHpRoot = new GameObject("WorldBars");
                _worldHpRoot.transform.SetParent(transform);
                _worldHpRoot.transform.localPosition = new Vector3(0f, 0.82f, 0f);

                CreateBarObj("Bg", _worldHpRoot.transform, Vector3.zero, new Vector2(1.1f, 0.18f), new Color(0.1f, 0.1f, 0.1f, 0.85f), 20);
                _hpFill = CreateBarObj("Hp", _worldHpRoot.transform, new Vector3(0, -0.03f, 0), new Vector2(1.04f, 0.08f), new Color(0.25f, 0.85f, 0.35f), 21).transform;
                _shieldFill = CreateBarObj("Shield", _worldHpRoot.transform, new Vector3(0, 0.04f, 0), new Vector2(1.04f, 0.06f), new Color(0.25f, 0.65f, 0.98f), 21).transform;
                _worldHpRoot.SetActive(false);
            }
        }

        private GameObject CreateBarObj(string name, Transform parent, Vector3 localPos, Vector2 size, Color c, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SquareSprite;
            sr.color = c;
            sr.sortingOrder = order;
            return go;
        }

        private SpriteRenderer CreateHandObj(string name, Color bodyColor, Vector3 localPos)
        {
            GameObject h = new GameObject(name);
            h.transform.SetParent(_weaponPivot);
            h.transform.localPosition = localPos;
            h.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            var sr = h.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.CircleSprite;
            sr.color = Color.Lerp(bodyColor, Color.black, 0.15f);
            sr.sortingOrder = 11;
            return sr;
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Rotate weapon pivot toward aim direction
            if (_weaponPivot != null && AimDirection.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
                _weaponPivot.rotation = Quaternion.Euler(0, 0, angle);
                if (_weaponSr != null) _weaponSr.flipY = AimDirection.x < -0.05f;
            }

            // Spring weapon recoil kickback smoothly back to rest
            if (_weaponSr != null && _weaponRecoilOffset > 0.001f)
            {
                _weaponRecoilOffset = Mathf.Lerp(_weaponRecoilOffset, 0f, Time.deltaTime * 18f);
                _weaponSr.transform.localPosition = _weaponBaseLocalPos - new Vector3(_weaponRecoilOffset, 0f, 0f);
            }

            // Decay temporary Overshield
            if (Overshield > 0f)
            {
                OvershieldTimeLeft -= Time.deltaTime;
                if (OvershieldTimeLeft <= 0f)
                {
                    Overshield = 0f;
                    OvershieldTimeLeft = 0f;
                }
            }
            if (_overshieldAuraSr != null)
            {
                bool showAura = Overshield > 0f && (_isVisibleToLocalPlayer || IsHumanPlayer) && !IsDropping;
                _overshieldAuraSr.enabled = showAura;
                if (showAura)
                {
                    float pulse = 1.16f + Mathf.Sin(Time.time * 6.5f) * 0.05f;
                    _overshieldAuraSr.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            // Decay knockback
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 8f);

            // Frost slow decay & subtle icy outline tint
            if (_frostTimer > 0f)
            {
                _frostTimer -= Time.deltaTime;
                if (_frostTimer <= 0f)
                {
                    _frostSlowRatio = 0f;
                    if (_outlineSr != null) _outlineSr.color = new Color(0.08f, 0.08f, 0.10f);
                }
                else if (_outlineSr != null)
                {
                    _outlineSr.color = new Color(0.32f, 0.85f, 1.0f);
                }
            }

            // Burn DoT tick & ember sparks
            if (_burnTimer > 0f)
            {
                _burnTimer -= Time.deltaTime;
                _burnTickAccum += Time.deltaTime;
                _burnVfxAccum += Time.deltaTime;
                if (_burnVfxAccum >= 0.18f && (_isVisibleToLocalPlayer || IsHumanPlayer))
                {
                    _burnVfxAccum = 0f;
                    Projectile.SpawnImpactSparks(transform.position + (Vector3)Random.insideUnitCircle * 0.25f, Vector2.up, new Color(1f, 0.45f, 0.10f), 2);
                }
                if (_burnTickAccum >= 0.45f)
                {
                    _burnTickAccum -= 0.45f;
                    TakeDamage(_burnDps * 0.45f, _burnAttacker, Vector2.zero, isStormDamage: false);
                    if (!IsAlive) return;
                }
            }

            // Bleedout while downed
            if (IsDowned)
            {
                DownedHealth -= 4.5f * Time.deltaTime;
                if (_bodySr != null)
                {
                    float pulse = 0.55f + Mathf.Sin(Time.time * 6f) * 0.20f;
                    _bodySr.color = Color.Lerp(_baseBodyColor, new Color(0.95f, 0.20f, 0.15f), pulse);
                }
                if (DownedHealth <= 0f)
                {
                    Die(null, false);
                    return;
                }
            }

            // Storm zone tick damage (bypasses shield, Fortnite-style)
            var zone = GameManager.Instance?.StormZone;
            if (zone != null && !zone.IsInsideSafeZone(transform.position))
            {
                _stormTickAccum += Time.deltaTime;
                if (_stormTickAccum >= 1.0f)
                {
                    _stormTickAccum -= 1.0f;
                    TakeDamage(zone.CurrentDamagePerSecond, null, Vector2.zero, isStormDamage: true);
                }
            }
            else
            {
                _stormTickAccum = 0f;
            }

            if (_worldHpRoot != null)
            {
                bool showBar = _isVisibleToLocalPlayer && (Time.time - _lastHurtHudTime < 4f || Health < 99f);
                _worldHpRoot.SetActive(showBar);
                if (showBar)
                {
                    _hpFill.localScale = new Vector3(1.04f * (Health / MaxHealth), 0.08f, 1f);
                    _shieldFill.localScale = new Vector3(1.04f * (Shield / MaxShield), 0.06f, 1f);
                }
            }
        }

        public void Move(Vector2 moveInput, bool sprinting)
        {
            if (!IsAlive || IsDropping) return;
            float speed = _baseMoveSpeed * (IsDowned ? 0.35f : (sprinting && !IsHealing ? 1.18f : 1.0f));

            if (sprinting && !IsHealing && !IsDowned && moveInput.sqrMagnitude > 0.15f)
            {
                _sprintStepTimer -= Time.deltaTime;
                if (_sprintStepTimer <= 0f)
                {
                    _sprintStepTimer = 0.22f;
                    if (_isVisibleToLocalPlayer || IsHumanPlayer)
                        Projectile.SpawnImpactSparks((Vector2)transform.position - moveInput.normalized * 0.28f, -moveInput.normalized, new Color(0.76f, 0.72f, 0.62f), 2);
                    if (IsHumanPlayer)
                        SoundLibrary.Play2D("footstep", 0.20f, 0.08f);
                }
            }

            if (IsHealing)
            {
                var heal = WeaponDatabase.Instance.GetHeal(Inventory.ActiveSlot.itemId);
                if (heal != null) speed *= heal.moveSpeedMultiplier;
            }
            else if (Inventory.ActiveSlot.itemType == SlotItemType.Weapon)
            {
                var w = WeaponDatabase.Instance.GetWeapon(Inventory.ActiveSlot.itemId);
                if (w != null) speed *= w.moveSpeedMultiplier;
            }

            if (_frostTimer > 0f && _frostSlowRatio > 0f)
                speed *= Mathf.Clamp(1f - _frostSlowRatio, 0.35f, 1f);

            Vector2 vel = moveInput * speed + _knockbackVel;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = vel;
#else
            _rb.velocity = vel;
#endif
        }

        public void ApplyBurn(float dps, float duration, CharacterEntity attacker)
        {
            if (!IsAlive) return;
            _burnDps = Mathf.Max(_burnDps, dps);
            _burnTimer = Mathf.Max(_burnTimer, duration);
            if (attacker != null) _burnAttacker = attacker;
        }

        public void ApplyFrostSlow(float slowRatio, float duration)
        {
            if (!IsAlive) return;
            _frostSlowRatio = Mathf.Max(_frostSlowRatio, slowRatio);
            _frostTimer = Mathf.Max(_frostTimer, duration);
        }

        public void HealFromLifesteal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void RefreshEquippedVisual()
        {
            if (_weaponSr == null) return;
            _weaponRecoilOffset = 0f;
            var slot = Inventory.ActiveSlot;
            if (slot.IsEmpty)
            {
                _weaponSr.enabled = false;
                if (_handLeftSr != null) _handLeftSr.transform.localPosition = new Vector3(0.38f, 0.30f, 0f);
                if (_handRightSr != null) _handRightSr.transform.localPosition = new Vector3(0.38f, -0.30f, 0f);
                return;
            }

            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    _weaponSr.enabled = _isVisibleToLocalPlayer;
                    _weaponSr.sprite = ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def);
                    _weaponSr.color = Color.white;
                    float scale = Mathf.Clamp(0.65f + def.barrelLength * 0.42f, 0.70f, 1.25f);
                    _weaponSr.transform.localScale = new Vector3(scale, scale, 1f);
                    _weaponBaseLocalPos = new Vector3(0.46f + def.barrelLength * 0.35f, -0.04f, 0f);
                    _weaponSr.transform.localPosition = _weaponBaseLocalPos;

                    bool twoHanded = def.barrelLength >= 0.60f;
                    if (_handRightSr != null) _handRightSr.transform.localPosition = new Vector3(0.42f, -0.15f, 0f);
                    if (_handLeftSr != null)
                        _handLeftSr.transform.localPosition = twoHanded ? new Vector3(0.66f, 0.06f, 0f) : new Vector3(0.34f, 0.28f, 0f);
                }
            }
            else if (slot.itemType == SlotItemType.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
                _weaponSr.enabled = _isVisibleToLocalPlayer;
                _weaponSr.sprite = heal != null ? ProceduralAssetFactory.GetHealSprite(heal.healType) : ProceduralAssetFactory.HealCrossSprite;
                _weaponSr.color = Color.white;
                _weaponSr.transform.localScale = new Vector3(0.50f, 0.50f, 1f);
                _weaponBaseLocalPos = new Vector3(0.50f, -0.05f, 0f);
                _weaponSr.transform.localPosition = _weaponBaseLocalPos;
                if (_handRightSr != null) _handRightSr.transform.localPosition = new Vector3(0.44f, -0.18f, 0f);
                if (_handLeftSr != null) _handLeftSr.transform.localPosition = new Vector3(0.44f, 0.14f, 0f);
            }

            CancelActiveAction();
        }

        public void HandleTrigger(bool fireHeld, bool fireDown)
        {
            if (!IsAlive || IsDropping || IsDowned) return;
            var slot = Inventory.ActiveSlot;
            if (slot.IsEmpty)
            {
                _spinUpProgress = 0f;
                return;
            }

            // Use Heal Item on Click
            if (slot.itemType == SlotItemType.Heal)
            {
                if (fireDown && !IsHealing)
                {
                    TryStartHeal();
                }
                return;
            }

            var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
            if (def == null) return;

            if (def.fireMode == WeaponFireMode.SpinUpAuto)
            {
                if (fireHeld)
                {
                    _spinUpProgress += Time.deltaTime;
                    if (_spinUpProgress >= def.spinUpTime && Time.time >= _nextFireTime)
                    {
                        FireWeapon(def, slot);
                    }
                }
                else
                {
                    _spinUpProgress = Mathf.Max(0f, _spinUpProgress - Time.deltaTime * 2f);
                }
                return;
            }

            bool wantsFire = def.fireMode == WeaponFireMode.FullAuto ? fireHeld : fireDown;
            if (wantsFire && Time.time >= _nextFireTime && !IsReloading)
            {
                if (def.fireMode == WeaponFireMode.Burst)
                {
                    StartCoroutine(FireBurstRoutine(def, slot));
                }
                else
                {
                    FireWeapon(def, slot);
                }
            }
        }

        private IEnumerator FireBurstRoutine(WeaponDefinition def, ItemSlot slot)
        {
            _nextFireTime = Time.time + (1f / Mathf.Max(0.1f, def.fireRate));
            for (int i = 0; i < def.burstCount; i++)
            {
                if (!IsAlive || Inventory.ActiveSlot != slot || slot.ammoInMag <= 0) break;
                ExecuteSingleShot(def, slot);
                yield return new WaitForSeconds(def.burstInterval);
            }
        }

        private void FireWeapon(WeaponDefinition def, ItemSlot slot)
        {
            if (def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable && slot.ammoInMag <= 0)
            {
                if (Inventory.GetAmmoReserve(def.ammoType) > 0)
                {
                    TryStartReload();
                }
                else if (IsHumanPlayer && Time.time - _lastEmptyClickTime > 0.28f)
                {
                    _lastEmptyClickTime = Time.time;
                    SoundLibrary.Play2D("empty_click", 0.5f, 0.05f);
                }
                return;
            }

            _nextFireTime = Time.time + (1f / Mathf.Max(0.1f, def.fireRate));
            ExecuteSingleShot(def, slot);
        }

        private void ExecuteSingleShot(WeaponDefinition def, ItemSlot slot)
        {
            CancelActiveAction();

            if (def.fireMode == WeaponFireMode.MeleeSwing)
            {
                PerformMeleeSwing(def);
                return;
            }

            if (def.fireMode == WeaponFireMode.PlaceObject)
            {
                PlaceShieldObject(def, slot);
                return;
            }

            if (def.ammoType == AmmoType.Consumable)
            {
                if (slot.stackCount <= 0) return;
                slot.stackCount--;
                Vector2 muzzle = (Vector2)transform.position + AimDirection.normalized * 0.65f;
                Projectile.SpawnGrenade(this, muzzle, AimDirection, def.projectileSpeed, def.baseDamage, def.fuseTime, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.grenadeEffect);
                if (IsHumanPlayer) SoundLibrary.Play2D("throw_grenade", 0.52f, 0.06f);
                else SoundLibrary.PlaySpatial("throw_grenade", transform.position, 16f, 0.36f, 0.08f);
                if (slot.stackCount <= 0) slot.Clear();
                Inventory.NotifyChanged();
                return;
            }

            if (def.ammoType != AmmoType.None)
            {
                if (slot.ammoInMag <= 0)
                {
                    TryStartReload();
                    return;
                }
                slot.ammoInMag--;
                Inventory.NotifyChanged();
            }

            float dmg = def.baseDamage * RarityUtility.GetDamageMultiplier(slot.rarity);
            Vector2 muzzlePos = (Vector2)transform.position + AimDirection.normalized * (0.55f + def.barrelLength * 0.5f);

            // Bullet visual sizing & tint per ammo/category/creative accent
            float lenScale = def.category == WeaponCategory.SniperRifle ? 1.55f : (def.specialEffect == WeaponSpecialEffect.PiercingLaser ? 1.75f : (def.ammoType == AmmoType.Heavy ? 1.25f : (def.category == WeaponCategory.Shotgun ? 0.72f : 1.0f)));
            float widScale = def.category == WeaponCategory.SniperRifle ? 1.22f : (def.specialEffect == WeaponSpecialEffect.PiercingLaser ? 1.35f : (def.category == WeaponCategory.Shotgun ? 0.85f : 1.0f));
            Color bulletCol = def.accentColor.a > 0.1f
                ? def.accentColor
                : def.ammoType switch
                {
                    AmmoType.Heavy => new Color(1f, 0.72f, 0.24f),
                    AmmoType.Shells => new Color(1f, 0.52f, 0.18f),
                    AmmoType.Medium => new Color(1f, 0.88f, 0.36f),
                    _ => new Color(1f, 0.94f, 0.55f)
                };

            for (int i = 0; i < Mathf.Max(1, def.pelletsPerShot); i++)
            {
                float spread = Random.Range(-def.spreadDegrees, def.spreadDegrees);
                Vector2 dir = Quaternion.Euler(0, 0, spread) * AimDirection.normalized;

                if (def.category == WeaponCategory.RocketLauncher)
                {
                    Projectile.SpawnRocket(this, muzzlePos, dir, def.projectileSpeed, dmg, def.range, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.specialEffect, def.specialPower, def.accentColor);
                }
                else if (def.category == WeaponCategory.GrenadeLauncher)
                {
                    Projectile.SpawnGrenade(this, muzzlePos, dir, def.projectileSpeed, dmg, def.fuseTime, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.grenadeEffect, def.specialEffect, def.specialPower);
                }
                else
                {
                    Projectile.SpawnBullet(this, muzzlePos, dir, def.projectileSpeed, dmg, def.range, def.knockbackForce, def.structureDamageMultiplier, bulletCol, lenScale, widScale, def.specialEffect, def.specialPower, def.pierceCount);
                }
            }

            // Recoil kickback & shell casing VFX
            float kick = def.category == WeaponCategory.Flamethrower ? 0.04f : Mathf.Clamp(0.08f + def.baseDamage * 0.003f, 0.10f, 0.28f);
            _weaponRecoilOffset = kick;

            if (_isVisibleToLocalPlayer || IsHumanPlayer)
            {
                if (def.noiseRadius > 10f)
                    SpawnMuzzleFlash(muzzlePos, def.ammoType == AmmoType.Heavy || def.category == WeaponCategory.Shotgun || def.category == WeaponCategory.Flamethrower ? 0.78f : 0.55f);
                if (def.ammoType != AmmoType.Explosive && def.category != WeaponCategory.Flamethrower && def.specialEffect != WeaponSpecialEffect.PiercingLaser && def.specialEffect != WeaponSpecialEffect.ChainLightning)
                    SpawnShellCasing();
            }

            // Weapon audio (2D for player, spatial attenuated for bots)
            string sndKey = SoundLibrary.GetWeaponSoundKey(def);
            if (IsHumanPlayer)
            {
                float vol = def.category == WeaponCategory.Flamethrower ? 0.55f : 0.88f;
                SoundLibrary.Play2D(sndKey, vol, 0.05f);
                float shotShake = def.category == WeaponCategory.SniperRifle || def.category == WeaponCategory.RocketLauncher
                    ? 0.22f
                    : (def.category == WeaponCategory.Shotgun ? 0.14f : (def.category == WeaponCategory.Flamethrower ? 0.02f : 0.045f));
                GetComponent<PlayerController>()?.AddCameraShake(shotShake);
            }
            else
            {
                SoundLibrary.PlaySpatial(sndKey, transform.position, Mathf.Max(34f, def.noiseRadius * 1.45f), 0.68f, 0.06f);
            }

            GameManager.Instance?.NotifyGunfire(transform.position, def.noiseRadius, this);

            if (slot.ammoInMag <= 0 && def.ammoType != AmmoType.None)
            {
                TryStartReload();
            }
        }

        private void SpawnMuzzleFlash(Vector2 pos, float scale)
        {
            GameObject flash = new GameObject("MuzzleFlash");
            flash.transform.position = pos;
            flash.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = flash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(1f, 0.86f, 0.36f, 0.95f);
            sr.sortingOrder = 16;
            Destroy(flash, 0.05f);
        }

        private void SpawnShellCasing()
        {
            Vector2 rightPerp = new Vector2(AimDirection.y, -AimDirection.x).normalized;
            Vector2 origin = (Vector2)transform.position + AimDirection.normalized * 0.35f + rightPerp * 0.15f;

            GameObject shell = new GameObject("ShellCasing");
            shell.transform.position = origin;
            shell.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            shell.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var sr = shell.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.ShellCasingSprite;
            sr.sortingOrder = 7;

            var fx = shell.AddComponent<QuickParticle>();
            fx.velocity = rightPerp * Random.Range(2.4f, 4.2f) + (-AimDirection.normalized * Random.Range(0.5f, 1.5f));
            fx.angularVelocity = Random.Range(-540f, 540f);
            fx.drag = 8f;
            fx.lifetime = 0.42f;
        }

        private void PerformMeleeSwing(WeaponDefinition def)
        {
            float dmg = def.baseDamage * RarityUtility.GetDamageMultiplier(Inventory.ActiveSlot.rarity);
            Vector2 origin = transform.position;
            Vector2 aim = AimDirection.normalized;
            _weaponRecoilOffset = -0.22f; // Lunge forward slightly

            // Slash VFX
            GameObject slash = new GameObject("MeleeSlash");
            slash.transform.position = origin + aim * (def.range * 0.5f);
            slash.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            slash.transform.localScale = new Vector3(def.range * 0.7f, def.range * 0.9f, 1f);
            var sr = slash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            sr.color = new Color(1f, 1f, 1f, 0.65f);
            sr.sortingOrder = 22;
            Destroy(slash, 0.12f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, def.range);
            foreach (var h in hits)
            {
                if (h.gameObject == gameObject || h.isTrigger) continue;
                Vector2 toTarget = ((Vector2)h.transform.position - origin).normalized;
                if (Vector2.Angle(aim, toTarget) > def.meleeArcDegrees * 0.5f) continue;

                var ce = h.GetComponent<CharacterEntity>();
                if (ce != null && ce.IsAlive) ce.TakeDamage(dmg, this, toTarget * def.knockbackForce, false);

                var sh = h.GetComponent<DeployableShield>();
                if (sh != null) sh.TakeDamage(dmg * def.structureDamageMultiplier);

                var pr = h.GetComponent<DestructibleProp>();
                if (pr != null) pr.TakeDamage(dmg * def.structureDamageMultiplier);
            }

            if (IsHumanPlayer) SoundLibrary.Play2D("melee_swing", 0.55f, 0.06f);
            else SoundLibrary.PlaySpatial("melee_swing", transform.position, 12f, 0.38f, 0.08f);
        }

        private void PlaceShieldObject(WeaponDefinition def, ItemSlot slot)
        {
            if (slot.stackCount <= 0) return;
            Vector2 placePos = (Vector2)transform.position + AimDirection.normalized * 1.45f;
            GameObject go = new GameObject($"Placed_{def.displayName}");
            go.transform.position = placePos;
            float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg - 90f;
            go.transform.rotation = Quaternion.Euler(0, 0, angle);

            var shield = go.AddComponent<DeployableShield>();
            shield.Initialize(def.placeableHP, def.placeableWidth, def.bodyColor, this, def.specialEffect == WeaponSpecialEffect.ChainLightning);

            slot.stackCount--;
            if (slot.stackCount <= 0) slot.Clear();
            Inventory.NotifyChanged();
            if (IsHumanPlayer) SoundLibrary.Play2D("place_shield", 0.60f, 0.04f);
            else SoundLibrary.PlaySpatial("place_shield", placePos, 16f, 0.42f, 0.06f);
        }

        public void TryStartReload()
        {
            if (IsReloading || IsHealing || IsDowned) return;
            var slot = Inventory.ActiveSlot;
            if (slot.itemType != SlotItemType.Weapon) return;

            var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
            if (def == null || def.ammoType == AmmoType.None || def.ammoType == AmmoType.Consumable) return;
            if (slot.ammoInMag >= def.magazineSize) return;
            if (Inventory.GetAmmoReserve(def.ammoType) <= 0) return;

            _activeActionCoroutine = StartCoroutine(ReloadRoutine(def, slot));
        }

        private IEnumerator ReloadRoutine(WeaponDefinition def, ItemSlot slot)
        {
            IsReloading = true;
            ReloadProgress = 0f;
            if (IsHumanPlayer) SoundLibrary.Play2D("reload_start", 0.48f, 0.04f);

            float elapsed = 0f;
            while (elapsed < def.reloadTime)
            {
                if (!IsAlive || Inventory.ActiveSlot != slot)
                {
                    IsReloading = false;
                    ReloadProgress = 0f;
                    yield break;
                }
                elapsed += Time.deltaTime;
                ReloadProgress = Mathf.Clamp01(elapsed / def.reloadTime);
                yield return null;
            }

            int needed = def.magazineSize - slot.ammoInMag;
            int loaded = Inventory.ConsumeAmmo(def.ammoType, needed);
            slot.ammoInMag += loaded;
            IsReloading = false;
            ReloadProgress = 0f;
            if (IsHumanPlayer) SoundLibrary.Play2D("reload_finish", 0.55f, 0.03f);
            Inventory.NotifyChanged();
        }

        public void TryStartHeal()
        {
            if (IsHealing || IsReloading || IsDowned) return;
            var slot = Inventory.ActiveSlot;
            if (slot.itemType != SlotItemType.Heal || slot.stackCount <= 0) return;

            var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
            if (heal == null) return;

            bool needsHp = heal.healthRestore > 0f && Health < heal.maxHealthCap;
            bool needsShield = heal.shieldRestore > 0f && Shield < heal.maxShieldCap;
            bool needsOvershield = heal.overshieldGrant > 0f && (Overshield < heal.overshieldGrant - 0.5f || OvershieldTimeLeft < heal.overshieldDuration * 0.6f);
            if (!needsHp && !needsShield && !needsOvershield) return;

            _activeActionCoroutine = StartCoroutine(HealRoutine(heal, slot));
        }

        private IEnumerator HealRoutine(HealItemDefinition heal, ItemSlot slot)
        {
            IsHealing = true;
            ActiveHealName = heal.displayName;
            HealProgress = 0f;
            float elapsed = 0f;
            while (elapsed < heal.castTime)
            {
                if (!IsAlive || Inventory.ActiveSlot != slot)
                {
                    IsHealing = false;
                    HealProgress = 0f;
                    yield break;
                }
                elapsed += Time.deltaTime;
                HealProgress = Mathf.Clamp01(elapsed / heal.castTime);
                yield return null;
            }

            if (heal.healthRestore > 0f)
                Health = Mathf.Min(heal.maxHealthCap, Health + heal.healthRestore);
            if (heal.shieldRestore > 0f)
                Shield = Mathf.Min(heal.maxShieldCap, Shield + heal.shieldRestore);
            if (heal.overshieldGrant > 0f)
            {
                Overshield = Mathf.Min(MaxOvershield, Mathf.Max(Overshield, heal.overshieldGrant));
                OvershieldTimeLeft = heal.overshieldDuration;
            }

            slot.stackCount--;
            if (slot.stackCount <= 0) slot.Clear();
            IsHealing = false;
            HealProgress = 0f;
            if (IsHumanPlayer) SoundLibrary.Play2D("heal_finish", 0.58f, 0.02f);
            Inventory.NotifyChanged();
        }

        public void CancelActiveAction()
        {
            if (_activeActionCoroutine != null)
            {
                StopCoroutine(_activeActionCoroutine);
                _activeActionCoroutine = null;
            }
            IsReloading = false;
            ReloadProgress = 0f;
            IsHealing = false;
            HealProgress = 0f;
        }

        public void TakeDamage(float amount, CharacterEntity attacker, Vector2 knockback, bool isStormDamage)
        {
            if (!IsAlive || amount <= 0f) return;
            if (attacker != null && attacker != this && IsSameTeam(attacker)) return;

            _lastHurtHudTime = Time.time;
            _knockbackVel += knockback;

            float overshieldAbsorb = 0f;
            float shieldAbsorb = 0f;
            float healthDmg = amount;
            bool shieldBroke = false;

            if (isStormDamage)
            {
                Health -= amount;
            }
            else
            {
                overshieldAbsorb = Mathf.Min(Overshield, amount);
                Overshield -= overshieldAbsorb;
                if (Overshield <= 0.01f) { Overshield = 0f; OvershieldTimeLeft = 0f; }

                float remainingAfterOver = amount - overshieldAbsorb;
                shieldAbsorb = Mathf.Min(Shield, remainingAfterOver);
                Shield -= shieldAbsorb;

                bool anyShieldHit = (overshieldAbsorb + shieldAbsorb) > 0.01f;
                shieldBroke = anyShieldHit && Overshield <= 0.01f && Shield <= 0.01f;
                healthDmg = remainingAfterOver - shieldAbsorb;
                Health -= healthDmg;

                if (attacker != null && attacker != this)
                {
                    attacker.DamageDealt += amount;
                    if (!IsHumanPlayer)
                    {
                        var bot = GetComponent<BotController>();
                        if (bot != null) bot.OnDamagedBy(attacker);
                    }
                }
            }

            bool killed = Health <= 0f;
            bool anyShieldAbsorbed = (overshieldAbsorb + shieldAbsorb) > 0.01f;
            bool pureShield = anyShieldAbsorbed && healthDmg <= 0.01f;

            // Character Visual Damage Feedback (Flash + Sparks)
            if (!IsDropping && (_isVisibleToLocalPlayer || IsHumanPlayer))
            {
                if (_hitFlashCoroutine != null) StopCoroutine(_hitFlashCoroutine);
                _hitFlashCoroutine = StartCoroutine(HitFlashRoutine(pureShield, isStormDamage, overshieldAbsorb > 0.01f));

                if (!isStormDamage)
                {
                    Color sparkCol = overshieldAbsorb > 0.01f
                        ? new Color(0.84f, 0.45f, 1f)
                        : (pureShield ? new Color(0.32f, 0.82f, 1f) : new Color(1f, 0.35f, 0.28f));
                    Projectile.SpawnImpactSparks(transform.position, -knockback, sparkCol, shieldBroke ? 8 : 5);
                }
            }

            // Local Player Hurt Feedback (UI Vignette, Camera Shake, Audio)
            if (IsHumanPlayer)
            {
                SoundLibrary.Play2D("hurt_player", isStormDamage ? 0.34f : 0.62f, 0.06f);
                float shake = isStormDamage ? 0.08f : Mathf.Clamp(amount * 0.008f, 0.12f, 0.42f);
                GetComponent<PlayerController>()?.AddCameraShake(shake);
                GameManager.Instance?.UI?.TriggerPlayerDamageFeedback(amount, isStormDamage, anyShieldAbsorbed);
            }

            // Local Player Dealing Damage Feedback (Hitmarker, Audio, Floating Damage Number)
            if (!isStormDamage && attacker != null && attacker != this && attacker.IsHumanPlayer)
            {
                if (killed) SoundLibrary.Play2D("kill_confirm", 0.72f, 0.02f);
                else if (shieldBroke) SoundLibrary.Play2D("shield_break", 0.70f, 0.03f);
                else if (pureShield) SoundLibrary.Play2D("hit_shield", 0.56f, 0.05f);
                else SoundLibrary.Play2D("hit_flesh", 0.58f, 0.05f);

                GameManager.Instance?.UI?.TriggerHitmarker(pureShield, shieldBroke, killed);

                Color numColor = killed
                    ? new Color(1f, 0.32f, 0.24f)
                    : (overshieldAbsorb > 0.01f ? new Color(0.86f, 0.52f, 1f) : (shieldBroke ? new Color(0.45f, 0.90f, 1f) : (pureShield ? new Color(0.35f, 0.76f, 1f) : Color.white)));
                FloatingDamagePopup.Spawn((Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), 0.75f), Mathf.RoundToInt(amount), numColor, killed || shieldBroke);
            }

            if (IsDowned)
            {
                DownedHealth -= amount;
                if (DownedHealth <= 0f)
                {
                    DownedHealth = 0f;
                    Die(attacker, isStormDamage);
                }
                return;
            }

            if (killed)
            {
                if (GameManager.Instance != null && GameManager.Instance.SelectedTeamMode != TeamMode.Solo && GameManager.Instance.HasAliveTeammate(this, excludeDowned: false))
                {
                    EnterDownedState(attacker);
                }
                else
                {
                    Health = 0f;
                    Die(attacker, isStormDamage);
                }
            }
        }

        private void EnterDownedState(CharacterEntity attacker)
        {
            IsDowned = true;
            Health = 0f;
            DownedHealth = 100f;
            ReviveProgress = 0f;
            CancelActiveAction();
            if (_weaponSr != null) _weaponSr.enabled = false;
            if (_isVisibleToLocalPlayer || IsHumanPlayer)
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(1f, 0.35f, 0.25f), 8);
            if (IsHumanPlayer) SoundLibrary.Play2D("downed", 0.55f, 0.0f);
        }

        public void AddReviveProgress(float deltaProgress)
        {
            if (!IsAlive || !IsDowned) return;
            ReviveProgress = Mathf.Clamp01(ReviveProgress + deltaProgress);
            if (ReviveProgress >= 1f)
            {
                IsDowned = false;
                Health = 35f;
                DownedHealth = 100f;
                ReviveProgress = 0f;
                if (_bodySr != null) _bodySr.color = _baseBodyColor;
                RefreshEquippedVisual();
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, new Color(0.35f, 0.95f, 0.55f), 10);
                if (IsHumanPlayer) SoundLibrary.Play2D("revive", 0.6f, 0.0f);
            }
        }

        public void RespawnAt(Vector2 pos)
        {
            IsAlive = true;
            IsDowned = false;
            Health = 100f;
            Shield = 0f;
            Overshield = 0f;
            DownedHealth = 100f;
            ReviveProgress = 0f;
            transform.position = pos;
            gameObject.SetActive(true);
            if (_bodySr != null) _bodySr.color = _baseBodyColor;
            var starterKnife = WeaponDatabase.Instance.GetWeapon("melee_knife");
            Inventory.TryAddWeapon(starterKnife, ItemRarity.Common, 1, false, pos);
            StartCoroutine(DropInRoutine(1.1f));
        }

        private IEnumerator HitFlashRoutine(bool hitShield, bool isStorm, bool hitOvershield)
        {
            if (_bodySr == null) yield break;
            Color flashCol = isStorm
                ? new Color(0.85f, 0.45f, 1f)
                : (hitOvershield ? new Color(0.92f, 0.58f, 1f) : (hitShield ? new Color(0.55f, 0.92f, 1f) : new Color(1f, 0.36f, 0.32f)));
            _bodySr.color = flashCol;
            yield return new WaitForSeconds(0.09f);
            if (_bodySr != null)
                _bodySr.color = _baseBodyColor;
            _hitFlashCoroutine = null;
        }

        private void Die(CharacterEntity killer, bool stormDeath)
        {
            if (!IsAlive) return;
            IsAlive = false;
            CancelActiveAction();

            if (killer != null && killer != this)
                killer.Kills++;

            if (_isVisibleToLocalPlayer || IsHumanPlayer)
                Projectile.SpawnImpactSparks(transform.position, Vector2.up, _baseBodyColor, 12);

            Inventory.DropAllOnDeath(transform.position);
            GameManager.Instance?.ReportElimination(this, killer, stormDeath);

            if (!IsHumanPlayer && (GameManager.Instance == null || GameManager.Instance.SelectedTeamMode == TeamMode.Solo))
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void SetVisibleInFog(bool visible)
        {
            _isVisibleToLocalPlayer = visible;
            if (_bodySr != null) _bodySr.enabled = visible;
            if (_outlineSr != null) _outlineSr.enabled = visible;
            if (_shadowSr != null) _shadowSr.enabled = visible && !IsDropping;
            if (_overshieldAuraSr != null) _overshieldAuraSr.enabled = visible && Overshield > 0f && !IsDropping;
            if (_handLeftSr != null) _handLeftSr.enabled = visible;
            if (_handRightSr != null) _handRightSr.enabled = visible;
            if (_weaponSr != null && !Inventory.ActiveSlot.IsEmpty) _weaponSr.enabled = visible;
        }

        public void PlayLocalSound(string key)
        {
            SoundLibrary.Play2D(key, 0.6f, 0.04f);
        }
    }

    /// <summary>
    /// Crisp world-space floating damage number popup for hit feedback.
    /// </summary>
    public class FloatingDamagePopup : MonoBehaviour
    {
        private TextMesh _tm;
        private float _age;
        private const float Lifetime = 0.62f;
        private Vector3 _vel;
        private Color _baseColor;

        public static void Spawn(Vector2 pos, int damageValue, Color color, bool emphasized)
        {
            if (damageValue <= 0) return;
            GameObject go = new GameObject("DmgPopup");
            go.transform.position = new Vector3(pos.x, pos.y, -0.5f);

            var tm = go.AddComponent<TextMesh>();
            tm.text = damageValue.ToString();
            tm.fontSize = emphasized ? 40 : 32;
            tm.characterSize = emphasized ? 0.14f : 0.115f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 50;

            var p = go.AddComponent<FloatingDamagePopup>();
            p._tm = tm;
            p._baseColor = color;
            p._vel = new Vector3(Random.Range(-0.45f, 0.45f), 2.1f, 0f);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += _vel * Time.deltaTime;
            _vel.y = Mathf.Lerp(_vel.y, 0.35f, Time.deltaTime * 5f);
            if (_tm != null)
            {
                Color c = _baseColor;
                c.a = Mathf.Clamp01(1f - (_age / Lifetime) * (_age / Lifetime));
                _tm.color = c;
            }
        }
    }
}
