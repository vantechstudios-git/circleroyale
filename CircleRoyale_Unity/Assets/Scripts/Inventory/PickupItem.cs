using UnityEngine;

namespace CircleRoyale
{
    public enum PickupKind
    {
        Weapon,
        Heal,
        Ammo
    }

    public class PickupItem : MonoBehaviour
    {
        public PickupKind kind;
        public string itemId;
        public ItemRarity rarity;
        public int amount;
        public AmmoType ammoType;

        private SpriteRenderer _iconSr;
        private SpriteRenderer _glowSr;
        private SpriteRenderer _auraRingSr;
        private float _baseGlowScale = 1.4f;
        private float _baseRingScale = 1.15f;
        private float _pulsePhase;

        public static PickupItem SpawnWeapon(Vector2 pos, WeaponDefinition def, ItemRarity rarity, int ammoOrCount)
        {
            GameObject go = new GameObject($"Pickup_{def.displayName}");
            go.transform.position = pos;
            var p = go.AddComponent<PickupItem>();
            p.kind = PickupKind.Weapon;
            p.itemId = def.id;
            p.rarity = rarity;
            p.amount = ammoOrCount;
            p.BuildVisuals(ProceduralAssetFactory.GetDetailedWeaponSprite(def.category, def), RarityUtility.GetColor(rarity), 1.05f);
            return p;
        }

        public static PickupItem SpawnHeal(Vector2 pos, HealItemDefinition heal, int count)
        {
            GameObject go = new GameObject($"Pickup_{heal.displayName}");
            go.transform.position = pos;
            var p = go.AddComponent<PickupItem>();
            p.kind = PickupKind.Heal;
            p.itemId = heal.id;
            p.rarity = heal.rarity;
            p.amount = count;
            p.BuildVisuals(ProceduralAssetFactory.GetHealSprite(heal.healType), heal.iconColor, 0.85f);
            return p;
        }

        public static PickupItem SpawnAmmo(Vector2 pos, AmmoType ammoType, int count)
        {
            GameObject go = new GameObject($"Pickup_Ammo_{ammoType}");
            go.transform.position = pos;
            var p = go.AddComponent<PickupItem>();
            p.kind = PickupKind.Ammo;
            p.ammoType = ammoType;
            p.amount = count;
            p.rarity = ItemRarity.Common;
            Color c = ammoType switch
            {
                AmmoType.Light => new Color(0.95f, 0.82f, 0.30f),
                AmmoType.Medium => new Color(0.35f, 0.78f, 0.42f),
                AmmoType.Heavy => new Color(0.86f, 0.36f, 0.28f),
                AmmoType.Shells => new Color(0.90f, 0.22f, 0.22f),
                AmmoType.Explosive => new Color(0.92f, 0.52f, 0.18f),
                _ => Color.white
            };
            p.BuildVisuals(ProceduralAssetFactory.GetAmmoSprite(ammoType), c, 0.72f);
            return p;
        }

        private void BuildVisuals(Sprite icon, Color accent, float scale)
        {
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.75f;

            _pulsePhase = Random.Range(0f, Mathf.PI * 2f);
            float rarityBoost = kind == PickupKind.Ammo ? 0f : (int)rarity * 0.16f;
            _baseGlowScale = (kind == PickupKind.Weapon ? 1.55f : 1.35f) + rarityBoost;
            _baseRingScale = (kind == PickupKind.Weapon ? 1.25f : 1.05f) + rarityBoost * 0.75f;
            float glowAlpha = kind == PickupKind.Ammo ? 0.45f : Mathf.Clamp(0.42f + (int)rarity * 0.08f, 0.42f, 0.92f);

            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(transform);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = new Vector3(_baseGlowScale, _baseGlowScale, 1f);
            _glowSr = glow.AddComponent<SpriteRenderer>();
            _glowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _glowSr.color = new Color(accent.r, accent.g, accent.b, glowAlpha);
            _glowSr.sortingOrder = -3;

            if (kind != PickupKind.Ammo && rarity >= ItemRarity.Uncommon)
            {
                GameObject ring = new GameObject("RarityAuraRing");
                ring.transform.SetParent(transform);
                ring.transform.localPosition = Vector3.zero;
                ring.transform.localScale = new Vector3(_baseRingScale, _baseRingScale, 1f);
                _auraRingSr = ring.AddComponent<SpriteRenderer>();
                _auraRingSr.sprite = ProceduralAssetFactory.CircleOutlineSprite;
                float ringAlpha = Mathf.Clamp(0.45f + (int)rarity * 0.09f, 0.45f, 0.95f);
                _auraRingSr.color = new Color(accent.r, accent.g, accent.b, ringAlpha);
                _auraRingSr.sortingOrder = -2;
            }

            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(transform);
            iconObj.transform.localPosition = Vector3.zero;
            iconObj.transform.localScale = new Vector3(scale, scale, 1f);
            _iconSr = iconObj.AddComponent<SpriteRenderer>();
            _iconSr.sprite = icon;
            _iconSr.color = Color.white;
            _iconSr.sortingOrder = -1;
        }

        private void Update()
        {
            if (kind == PickupKind.Ammo || rarity < ItemRarity.Rare) return;
            float pulse = 1f + Mathf.Sin(Time.time * 4.2f + _pulsePhase) * 0.10f;
            if (_glowSr != null)
                _glowSr.transform.localScale = new Vector3(_baseGlowScale * pulse, _baseGlowScale * pulse, 1f);
            if (_auraRingSr != null)
                _auraRingSr.transform.localScale = new Vector3(_baseRingScale * pulse, _baseRingScale * pulse, 1f);
        }

        public string GetPromptLabel()
        {
            if (kind == PickupKind.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(itemId);
                string n = def != null ? def.displayName : itemId;
                return $"[E] {n} ({RarityUtility.GetGermanName(rarity)}) aufheben";
            }
            if (kind == PickupKind.Heal)
            {
                var h = WeaponDatabase.Instance.GetHeal(itemId);
                string n = h != null ? h.displayName : itemId;
                return $"[E] {n} x{amount} aufheben";
            }
            return $"[E] Munition ({ammoType}) +{amount}";
        }

        public bool TryPickUp(CharacterEntity picker, bool allowSwapActive)
        {
            if (picker == null || !picker.IsAlive) return false;
            var inv = picker.Inventory;

            if (kind == PickupKind.Ammo)
            {
                inv.AddAmmo(ammoType, amount);
                if (picker.IsHumanPlayer) picker.PlayLocalSound("ammo_pickup");
                Destroy(gameObject);
                return true;
            }
            if (kind == PickupKind.Weapon)
            {
                var def = WeaponDatabase.Instance.GetWeapon(itemId);
                if (inv.TryAddWeapon(def, rarity, amount, allowSwapActive, picker.transform.position))
                {
                    // Also grant a small starter ammo pack on weapon pickup if player has low reserve
                    if (def != null && def.ammoType != AmmoType.None && def.ammoType != AmmoType.Consumable)
                    {
                        if (inv.GetAmmoReserve(def.ammoType) < def.magazineSize)
                            inv.AddAmmo(def.ammoType, def.magazineSize);
                    }
                    picker.PlayLocalSound("pickup");
                    Destroy(gameObject);
                    return true;
                }
            }
            if (kind == PickupKind.Heal)
            {
                var heal = WeaponDatabase.Instance.GetHeal(itemId);
                if (inv.TryAddHeal(heal, amount, allowSwapActive, picker.transform.position))
                {
                    picker.PlayLocalSound("pickup");
                    Destroy(gameObject);
                    return true;
                }
            }
            return false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (kind != PickupKind.Ammo) return;
            var ce = other.GetComponent<CharacterEntity>();
            if (ce != null && ce.IsAlive)
            {
                TryPickUp(ce, false);
            }
        }
    }
}
