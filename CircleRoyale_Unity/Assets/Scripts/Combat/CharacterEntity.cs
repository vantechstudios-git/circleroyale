using System.Collections;
using UnityEngine;

namespace CircleRoyale
{
    public class CharacterEntity : MonoBehaviour
    {
        public string PlayerName { get; private set; }
        public bool IsHumanPlayer { get; private set; }
        public bool IsAlive { get; private set; } = true;

        // 100 Health + 100 Shield (start 100 HP / 0 Shield)
        public float Health { get; private set; } = 100f;
        public float Shield { get; private set; } = 0f;
        public const float MaxHealth = 100f;
        public const float MaxShield = 100f;

        public int Kills { get; set; }
        public float DamageDealt { get; set; }
        public Vector2 AimDirection { get; set; } = Vector2.right;

        public InventorySystem Inventory { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress { get; private set; }
        public bool IsHealing { get; private set; }
        public float HealProgress { get; private set; }
        public string ActiveHealName { get; private set; }

        private Rigidbody2D _rb;
        private AudioSource _audio;
        private SpriteRenderer _bodySr;
        private SpriteRenderer _weaponSr;
        private Transform _weaponPivot;
        private GameObject _worldHpRoot;
        private Transform _hpFill;
        private Transform _shieldFill;

        private float _baseMoveSpeed = 6.2f;
        private float _nextFireTime;
        private float _spinUpProgress;
        private float _stormTickAccum;
        private Vector2 _knockbackVel;
        private Coroutine _activeActionCoroutine;
        private bool _isVisibleToLocalPlayer = true;
        private float _lastHurtHudTime;
        public bool IsDropping { get; private set; }

        public void Initialize(string playerName, bool isHuman, Color bodyColor, BotDifficulty difficulty = BotDifficulty.Normal)
        {
            PlayerName = playerName;
            IsHumanPlayer = isHuman;
            IsAlive = true;
            Health = 100f;
            Shield = 0f;
            Kills = 0;
            DamageDealt = 0f;

            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.44f;

            Inventory = gameObject.AddComponent<InventorySystem>();
            Inventory.OnInventoryChanged += RefreshEquippedVisual;

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = isHuman ? 0f : 0.85f;
            _audio.maxDistance = 28f;

            BuildVisuals(bodyColor);

            if (isHuman)
            {
                gameObject.AddComponent<PlayerController>();
            }
            else
            {
                var bot = gameObject.AddComponent<BotController>();
                bot.SetDifficulty(difficulty);
            }

            StartCoroutine(DropInRoutine(1.05f));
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
            rSr.color = new Color(1f, 1f, 1f, 0.45f);
            rSr.sortingOrder = 6;

            float elapsed = 0f;
            Vector3 startScale = new Vector3(2.4f, 2.4f, 1f);
            Vector3 endScale = new Vector3(0.92f, 0.92f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                float ringS = Mathf.Lerp(2.2f, 0.85f, ease);
                ring.transform.localScale = new Vector3(ringS, ringS, 1f);
                if (_bodySr != null)
                {
                    Color c = _bodySr.color;
                    c.a = Mathf.Lerp(0.35f, 1f, ease);
                    _bodySr.color = c;
                }
                yield return null;
            }

            transform.localScale = endScale;
            if (_bodySr != null)
            {
                Color c = _bodySr.color;
                c.a = 1f;
                _bodySr.color = c;
            }
            if (col != null) col.enabled = true;
            Destroy(ring);
            IsDropping = false;
        }

        private void BuildVisuals(Color bodyColor)
        {
            // Outline ring
            GameObject outline = new GameObject("Outline");
            outline.transform.SetParent(transform);
            outline.transform.localPosition = Vector3.zero;
            outline.transform.localScale = new Vector3(0.96f, 0.96f, 1f);
            var outSr = outline.AddComponent<SpriteRenderer>();
            outSr.sprite = ProceduralAssetFactory.CircleSprite;
            outSr.color = new Color(0.08f, 0.08f, 0.10f);
            outSr.sortingOrder = 8;

            // Circle body
            _bodySr = gameObject.AddComponent<SpriteRenderer>();
            _bodySr.sprite = ProceduralAssetFactory.CircleSprite;
            _bodySr.color = bodyColor;
            _bodySr.sortingOrder = 9;
            transform.localScale = new Vector3(0.92f, 0.92f, 1f);

            // Weapon Pivot & Sprite
            GameObject pivot = new GameObject("WeaponPivot");
            pivot.transform.SetParent(transform);
            pivot.transform.localPosition = Vector3.zero;
            _weaponPivot = pivot.transform;

            GameObject wObj = new GameObject("WeaponModel");
            wObj.transform.SetParent(_weaponPivot);
            wObj.transform.localPosition = new Vector3(0.58f, -0.14f, 0f);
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

                var bg = CreateBarObj("Bg", _worldHpRoot.transform, Vector3.zero, new Vector2(1.1f, 0.18f), new Color(0.1f, 0.1f, 0.1f, 0.85f), 20);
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

        private void Update()
        {
            if (!IsAlive) return;

            // Rotate weapon pivot toward aim direction
            if (_weaponPivot != null && AimDirection.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
                _weaponPivot.rotation = Quaternion.Euler(0, 0, angle);
            }

            // Decay knockback
            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.deltaTime * 8f);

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
            float speed = _baseMoveSpeed * (sprinting && !IsHealing ? 1.18f : 1.0f);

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

            Vector2 vel = moveInput * speed + _knockbackVel;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = vel;
#else
            _rb.velocity = vel;
#endif
        }

        public void RefreshEquippedVisual()
        {
            if (_weaponSr == null) return;
            var slot = Inventory.ActiveSlot;
            if (slot.IsEmpty)
            {
                _weaponSr.enabled = false;
                return;
            }

            if (slot.itemType == SlotItemType.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(slot.itemId);
                if (def != null)
                {
                    _weaponSr.enabled = true;
                    _weaponSr.sprite = ProceduralAssetFactory.SquareSprite;
                    _weaponSr.color = def.bodyColor;
                    _weaponSr.transform.localScale = new Vector3(def.barrelLength, def.barrelWidth, 1f);
                    _weaponSr.transform.localPosition = new Vector3(0.42f + def.barrelLength * 0.45f, -0.14f, 0f);
                }
            }
            else if (slot.itemType == SlotItemType.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
                _weaponSr.enabled = true;
                _weaponSr.sprite = ProceduralAssetFactory.CircleSprite;
                _weaponSr.color = heal != null ? heal.iconColor : Color.green;
                _weaponSr.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
                _weaponSr.transform.localPosition = new Vector3(0.45f, -0.14f, 0f);
            }

            CancelActiveAction();
        }

        public void HandleTrigger(bool fireHeld, bool fireDown)
        {
            if (!IsAlive || IsDropping) return;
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
                TryStartReload();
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

            for (int i = 0; i < Mathf.Max(1, def.pelletsPerShot); i++)
            {
                float spread = Random.Range(-def.spreadDegrees, def.spreadDegrees);
                Vector2 dir = Quaternion.Euler(0, 0, spread) * AimDirection.normalized;

                if (def.category == WeaponCategory.RocketLauncher)
                {
                    Projectile.SpawnRocket(this, muzzlePos, dir, def.projectileSpeed, dmg, def.range, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor);
                }
                else if (def.category == WeaponCategory.GrenadeLauncher)
                {
                    Projectile.SpawnGrenade(this, muzzlePos, dir, def.projectileSpeed, dmg, def.fuseTime, def.explosionRadius, def.knockbackForce, def.structureDamageMultiplier, def.selfDamageFactor, def.grenadeEffect);
                }
                else
                {
                    Color bulletCol = def.ammoType == AmmoType.Heavy ? new Color(1f, 0.72f, 0.2f) : new Color(1f, 0.92f, 0.45f);
                    Projectile.SpawnBullet(this, muzzlePos, dir, def.projectileSpeed, dmg, def.range, def.knockbackForce, def.structureDamageMultiplier, bulletCol);
                }
            }

            if (IsHumanPlayer)
            {
                string snd = def.category == WeaponCategory.SniperRifle ? "shoot_sniper" : (def.baseDamage >= 35f ? "shoot_heavy" : "shoot_light");
                PlayLocalSound(snd);
            }
            GameManager.Instance?.NotifyGunfire(transform.position, def.noiseRadius, this);

            if (slot.ammoInMag <= 0 && def.ammoType != AmmoType.None)
            {
                TryStartReload();
            }
        }

        private void PerformMeleeSwing(WeaponDefinition def)
        {
            float dmg = def.baseDamage * RarityUtility.GetDamageMultiplier(Inventory.ActiveSlot.rarity);
            Vector2 origin = transform.position;
            Vector2 aim = AimDirection.normalized;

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
            if (IsHumanPlayer) PlayLocalSound("shoot_light");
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
            shield.Initialize(def.placeableHP, def.placeableWidth, def.bodyColor);

            slot.stackCount--;
            if (slot.stackCount <= 0) slot.Clear();
            Inventory.NotifyChanged();
            if (IsHumanPlayer) PlayLocalSound("pickup");
        }

        public void TryStartReload()
        {
            if (IsReloading || IsHealing) return;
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
            Inventory.NotifyChanged();
        }

        public void TryStartHeal()
        {
            if (IsHealing || IsReloading) return;
            var slot = Inventory.ActiveSlot;
            if (slot.itemType != SlotItemType.Heal || slot.stackCount <= 0) return;

            var heal = WeaponDatabase.Instance.GetHeal(slot.itemId);
            if (heal == null) return;

            bool needsHp = heal.healthRestore > 0f && Health < heal.maxHealthCap;
            bool needsShield = heal.shieldRestore > 0f && Shield < heal.maxShieldCap;
            if (!needsHp && !needsShield) return;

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

            slot.stackCount--;
            if (slot.stackCount <= 0) slot.Clear();
            IsHealing = false;
            HealProgress = 0f;
            if (IsHumanPlayer) PlayLocalSound("heal");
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

            _lastHurtHudTime = Time.time;
            _knockbackVel += knockback;

            if (isStormDamage)
            {
                Health -= amount;
            }
            else
            {
                float shieldAbsorb = Mathf.Min(Shield, amount);
                Shield -= shieldAbsorb;
                float remaining = amount - shieldAbsorb;
                Health -= remaining;

                if (attacker != null && attacker != this)
                {
                    attacker.DamageDealt += amount;
                    if (attacker.IsHumanPlayer) attacker.PlayLocalSound("hitmarker");
                }
            }

            if (Health <= 0f)
            {
                Health = 0f;
                Die(attacker, isStormDamage);
            }
        }

        private void Die(CharacterEntity killer, bool stormDeath)
        {
            if (!IsAlive) return;
            IsAlive = false;
            CancelActiveAction();

            if (killer != null && killer != this)
                killer.Kills++;

            Inventory.DropAllOnDeath(transform.position);
            GameManager.Instance?.ReportElimination(this, killer, stormDeath);

            if (!IsHumanPlayer)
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
            if (_weaponSr != null && !Inventory.ActiveSlot.IsEmpty) _weaponSr.enabled = visible;
        }

        public void PlayLocalSound(string key)
        {
            if (_audio == null) return;
            var clip = ProceduralAssetFactory.GetSound(key);
            if (clip != null) _audio.PlayOneShot(clip);
        }
    }
}
