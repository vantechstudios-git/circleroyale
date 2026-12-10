using UnityEngine;

namespace CircleRoyale
{
    public class LootChest : MonoBehaviour
    {
        public bool IsOpened { get; private set; }

        private SpriteRenderer _sr;
        private SpriteRenderer _glowSr;

        public void Initialize()
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ProceduralAssetFactory.ChestClosedSprite;
            _sr.sortingOrder = 0;

            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 0.9f);

            GameObject shadow = new GameObject("ChestShadow");
            shadow.transform.SetParent(transform);
            shadow.transform.localPosition = new Vector3(0.08f, -0.10f, 0f);
            shadow.transform.localScale = new Vector3(1.35f, 1.05f, 1f);
            var shSr = shadow.AddComponent<SpriteRenderer>();
            shSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            shSr.color = new Color(0f, 0f, 0f, 0.42f);
            shSr.sortingOrder = -2;

            GameObject glow = new GameObject("ChestGlow");
            glow.transform.SetParent(transform);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = new Vector3(2.1f, 2.1f, 1f);
            _glowSr = glow.AddComponent<SpriteRenderer>();
            _glowSr.sprite = ProceduralAssetFactory.SoftGlowSprite;
            _glowSr.color = new Color(1f, 0.84f, 0.28f, 0.55f);
            _glowSr.sortingOrder = -1;
        }

        public string GetPromptLabel() => "[E] Kiste öffnen";

        public void Open(CharacterEntity opener)
        {
            if (IsOpened) return;
            IsOpened = true;

            _sr.sprite = ProceduralAssetFactory.ChestOpenSprite;
            if (_glowSr != null) _glowSr.enabled = false;

            if (opener != null && opener.IsHumanPlayer)
                opener.PlayLocalSound("chest_open");

            Vector2 origin = transform.position;

            // 1. Guaranteed Weapon (no melee weapons from chests!)
            var weapon = WeaponDatabase.Instance.GetRandomWeapon(allowHighTier: true, allowMelee: false);
            var rarity = WeaponDatabase.RollRarity(isChest: true);
            int magOrStack = weapon.maxStackCount > 1 ? Random.Range(1, weapon.maxStackCount + 1) : weapon.magazineSize;
            PickupItem.SpawnWeapon(origin + ScatterOffset(0), weapon, rarity, magOrStack);

            // 2. Guaranteed Matching Ammo
            if (weapon.ammoType != AmmoType.None && weapon.ammoType != AmmoType.Consumable)
            {
                int ammoAmt = weapon.ammoType == AmmoType.Explosive ? 3 : weapon.magazineSize * 2;
                PickupItem.SpawnAmmo(origin + ScatterOffset(1), weapon.ammoType, ammoAmt);
            }

            // 3. Guaranteed Heal/Shield
            var heal = WeaponDatabase.Instance.GetRandomHeal();
            int healCnt = heal.healType switch
            {
                HealType.Bandage => 4,
                HealType.MiniShield => 2,
                HealType.ChugSplash => 2,
                HealType.MedMist => 2,
                _ => 1
            };
            PickupItem.SpawnHeal(origin + ScatterOffset(2), heal, healCnt);

            // 4. Optional Bonus Throwable / Shield (40%)
            if (Random.value < 0.40f)
            {
                var bonusPool = new[] { "nade_frag", "nade_smoke", "nade_shock", "nade_molotov", "nade_cluster", "place_riotshield", "place_barricade", "place_tesla" };
                string bonusId = bonusPool[Random.Range(0, bonusPool.Length)];
                var bonusDef = WeaponDatabase.Instance.GetWeapon(bonusId);
                if (bonusDef != null)
                {
                    PickupItem.SpawnWeapon(origin + ScatterOffset(3), bonusDef, WeaponDatabase.RollRarity(isChest: true), Random.Range(1, bonusDef.maxStackCount + 1));
                }
            }
        }

        private Vector2 ScatterOffset(int index)
        {
            float angle = (index * 90f + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1.05f, 1.45f);
        }
    }
}
