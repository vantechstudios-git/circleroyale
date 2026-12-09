using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    [CreateAssetMenu(fileName = "CircleRoyaleDatabase", menuName = "Circle Royale/Weapon & Heal Database")]
    public class WeaponDatabase : ScriptableObject
    {
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();
        public List<HealItemDefinition> healItems = new List<HealItemDefinition>();

        private Dictionary<string, WeaponDefinition> _weaponMap;
        private Dictionary<string, HealItemDefinition> _healMap;

        private static WeaponDatabase _runtimeInstance;

        public static WeaponDatabase Instance
        {
            get
            {
                if (_runtimeInstance == null)
                {
                    _runtimeInstance = Resources.Load<WeaponDatabase>("Data/CircleRoyaleDatabase");
                    if (_runtimeInstance == null)
                    {
                        _runtimeInstance = CreateInstance<WeaponDatabase>();
                        _runtimeInstance.PopulateDefaults();
                    }
                    _runtimeInstance.RebuildLookup();
                }
                return _runtimeInstance;
            }
        }

        public void RebuildLookup()
        {
            _weaponMap = new Dictionary<string, WeaponDefinition>();
            foreach (var w in weapons)
            {
                if (!string.IsNullOrEmpty(w.id))
                    _weaponMap[w.id] = w;
            }

            _healMap = new Dictionary<string, HealItemDefinition>();
            foreach (var h in healItems)
            {
                if (!string.IsNullOrEmpty(h.id))
                    _healMap[h.id] = h;
            }
        }

        public WeaponDefinition GetWeapon(string id)
        {
            if (_weaponMap == null) RebuildLookup();
            return id != null && _weaponMap.TryGetValue(id, out var w) ? w : null;
        }

        public HealItemDefinition GetHeal(string id)
        {
            if (_healMap == null) RebuildLookup();
            return id != null && _healMap.TryGetValue(id, out var h) ? h : null;
        }

        public WeaponDefinition GetRandomWeapon(bool allowHighTier = true)
        {
            if (weapons.Count == 0) PopulateDefaults();
            float total = 0f;
            foreach (var w in weapons)
            {
                if (!allowHighTier && (w.category == WeaponCategory.Minigun || w.category == WeaponCategory.RocketLauncher || w.category == WeaponCategory.SniperRifle))
                    continue;
                total += Mathf.Max(0.05f, w.dropWeight);
            }

            float roll = Random.Range(0f, total);
            float acc = 0f;
            foreach (var w in weapons)
            {
                if (!allowHighTier && (w.category == WeaponCategory.Minigun || w.category == WeaponCategory.RocketLauncher || w.category == WeaponCategory.SniperRifle))
                    continue;
                acc += Mathf.Max(0.05f, w.dropWeight);
                if (roll <= acc) return w;
            }
            return weapons[0];
        }

        public HealItemDefinition GetRandomHeal()
        {
            if (healItems.Count == 0) PopulateDefaults();
            float total = 0f;
            foreach (var h in healItems) total += Mathf.Max(0.05f, h.dropWeight);
            float roll = Random.Range(0f, total);
            float acc = 0f;
            foreach (var h in healItems)
            {
                acc += Mathf.Max(0.05f, h.dropWeight);
                if (roll <= acc) return h;
            }
            return healItems[0];
        }

        public static ItemRarity RollRarity(bool isChest)
        {
            float r = Random.value;
            if (isChest)
            {
                if (r < 0.10f) return ItemRarity.Legendary;
                if (r < 0.28f) return ItemRarity.Epic;
                if (r < 0.56f) return ItemRarity.Rare;
                if (r < 0.85f) return ItemRarity.Uncommon;
                return ItemRarity.Common;
            }
            else
            {
                if (r < 0.03f) return ItemRarity.Legendary;
                if (r < 0.11f) return ItemRarity.Epic;
                if (r < 0.30f) return ItemRarity.Rare;
                if (r < 0.62f) return ItemRarity.Uncommon;
                return ItemRarity.Common;
            }
        }

        [ContextMenu("Populate Balanced Default Weapons & Heals")]
        public void PopulateDefaults()
        {
            weapons.Clear();
            healItems.Clear();

            // 1. Pistolen
            weapons.Add(new WeaponDefinition
            {
                id = "pistol_p9", displayName = "P9 Tactical", category = WeaponCategory.Pistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Light,
                baseDamage = 21f, fireRate = 6.2f, magazineSize = 15, reloadTime = 1.25f,
                projectileSpeed = 38f, range = 20f, spreadDegrees = 2.6f, moveSpeedMultiplier = 1.04f,
                noiseRadius = 20f, botPreferredMinRange = 2f, botPreferredMaxRange = 14f, dropWeight = 1.4f,
                bodyColor = new Color(0.28f, 0.30f, 0.34f), barrelLength = 0.45f, barrelWidth = 0.11f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "pistol_whisper", displayName = "Whisper .22 (Schallgedämpft)", category = WeaponCategory.Pistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Light,
                baseDamage = 19f, fireRate = 6.8f, magazineSize = 12, reloadTime = 1.15f,
                projectileSpeed = 40f, range = 21f, spreadDegrees = 1.8f, moveSpeedMultiplier = 1.05f,
                noiseRadius = 8f, botPreferredMinRange = 2f, botPreferredMaxRange = 15f, dropWeight = 1.0f,
                bodyColor = new Color(0.18f, 0.20f, 0.22f), barrelLength = 0.56f, barrelWidth = 0.10f
            });

            // 2. Schwere Pistolen
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_magnum", displayName = "Desert Magnum .50", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 48f, fireRate = 2.1f, magazineSize = 7, reloadTime = 1.75f,
                projectileSpeed = 48f, range = 26f, spreadDegrees = 2.2f, knockbackForce = 3.0f,
                moveSpeedMultiplier = 0.99f, noiseRadius = 32f, botPreferredMinRange = 4f, botPreferredMaxRange = 19f, dropWeight = 0.85f,
                bodyColor = new Color(0.72f, 0.74f, 0.78f), barrelLength = 0.55f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "hpistol_revolver", displayName = "Iron Six-Shooter", category = WeaponCategory.HeavyPistol,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 44f, fireRate = 2.6f, magazineSize = 6, reloadTime = 1.6f,
                projectileSpeed = 45f, range = 24f, spreadDegrees = 2.0f, knockbackForce = 2.4f,
                moveSpeedMultiplier = 1.0f, noiseRadius = 29f, botPreferredMinRange = 3f, botPreferredMaxRange = 17f, dropWeight = 0.9f,
                bodyColor = new Color(0.45f, 0.35f, 0.26f), barrelLength = 0.52f, barrelWidth = 0.13f
            });

            // 3. Autopistolen
            weapons.Add(new WeaponDefinition
            {
                id = "apistol_g18", displayName = "G18 Auto-Pistol", category = WeaponCategory.AutoPistol,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                baseDamage = 13f, fireRate = 12.5f, magazineSize = 22, reloadTime = 1.35f,
                projectileSpeed = 36f, range = 16f, spreadDegrees = 6.2f, moveSpeedMultiplier = 1.03f,
                noiseRadius = 22f, botPreferredMinRange = 1.5f, botPreferredMaxRange = 11f, dropWeight = 1.15f,
                bodyColor = new Color(0.22f, 0.24f, 0.28f), barrelLength = 0.48f, barrelWidth = 0.12f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "apistol_viper", displayName = "Viper Burst-3", category = WeaponCategory.AutoPistol,
                fireMode = WeaponFireMode.Burst, ammoType = AmmoType.Light,
                baseDamage = 16f, fireRate = 4.2f, burstCount = 3, burstInterval = 0.055f,
                magazineSize = 21, reloadTime = 1.4f, projectileSpeed = 38f, range = 18f, spreadDegrees = 3.8f,
                moveSpeedMultiplier = 1.02f, noiseRadius = 21f, botPreferredMinRange = 2f, botPreferredMaxRange = 13f, dropWeight = 0.95f,
                bodyColor = new Color(0.28f, 0.34f, 0.30f), barrelLength = 0.50f, barrelWidth = 0.12f
            });

            // 4. Maschinenpistolen (SMGs)
            weapons.Add(new WeaponDefinition
            {
                id = "smg_vector", displayName = "Vector-9 SMG", category = WeaponCategory.SMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                baseDamage = 14f, fireRate = 14.0f, magazineSize = 32, reloadTime = 1.6f,
                projectileSpeed = 40f, range = 18f, spreadDegrees = 4.8f, moveSpeedMultiplier = 1.01f,
                noiseRadius = 24f, botPreferredMinRange = 1.5f, botPreferredMaxRange = 13f, dropWeight = 1.25f,
                bodyColor = new Color(0.20f, 0.22f, 0.25f), barrelLength = 0.62f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "smg_mp45", displayName = "MP-45 Tactical", category = WeaponCategory.SMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Light,
                baseDamage = 17f, fireRate = 10.2f, magazineSize = 30, reloadTime = 1.55f,
                projectileSpeed = 42f, range = 20f, spreadDegrees = 3.8f, moveSpeedMultiplier = 1.00f,
                noiseRadius = 23f, botPreferredMinRange = 2f, botPreferredMaxRange = 15f, dropWeight = 1.25f,
                bodyColor = new Color(0.26f, 0.28f, 0.30f), barrelLength = 0.64f, barrelWidth = 0.14f
            });

            // 5. Sturmgewehre (Assault Rifles)
            weapons.Add(new WeaponDefinition
            {
                id = "ar_m4a1", displayName = "M4A1 Carbine", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 23f, fireRate = 8.2f, magazineSize = 30, reloadTime = 1.95f,
                projectileSpeed = 48f, range = 28f, spreadDegrees = 2.8f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 28f, botPreferredMinRange = 5f, botPreferredMaxRange = 22f, dropWeight = 1.35f,
                bodyColor = new Color(0.24f, 0.25f, 0.27f), barrelLength = 0.78f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "ar_ak74", displayName = "AK-74 Heavy", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 28f, fireRate = 6.5f, magazineSize = 30, reloadTime = 2.15f,
                projectileSpeed = 47f, range = 27f, spreadDegrees = 3.6f, moveSpeedMultiplier = 0.95f,
                noiseRadius = 31f, botPreferredMinRange = 5f, botPreferredMaxRange = 21f, dropWeight = 1.25f,
                bodyColor = new Color(0.46f, 0.29f, 0.17f), barrelLength = 0.80f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "ar_scar", displayName = "SCAR-L Precision", category = WeaponCategory.AssaultRifle,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 26f, fireRate = 7.4f, magazineSize = 30, reloadTime = 1.85f,
                projectileSpeed = 50f, range = 30f, spreadDegrees = 2.1f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 29f, botPreferredMinRange = 6f, botPreferredMaxRange = 24f, dropWeight = 0.95f,
                bodyColor = new Color(0.76f, 0.67f, 0.45f), barrelLength = 0.80f, barrelWidth = 0.15f
            });

            // 6. MGs (LMGs)
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_m249", displayName = "M249 SAW", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 22f, fireRate = 9.8f, magazineSize = 100, reloadTime = 3.6f,
                projectileSpeed = 46f, range = 27f, spreadDegrees = 4.6f, structureDamageMultiplier = 1.4f,
                moveSpeedMultiplier = 0.84f, noiseRadius = 34f, botPreferredMinRange = 5f, botPreferredMaxRange = 21f, dropWeight = 0.65f,
                bodyColor = new Color(0.28f, 0.32f, 0.26f), barrelLength = 0.88f, barrelWidth = 0.19f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "lmg_rpk", displayName = "RPK Drum LMG", category = WeaponCategory.LMG,
                fireMode = WeaponFireMode.FullAuto, ammoType = AmmoType.Medium,
                baseDamage = 25f, fireRate = 7.8f, magazineSize = 75, reloadTime = 2.95f,
                projectileSpeed = 47f, range = 28f, spreadDegrees = 3.9f, structureDamageMultiplier = 1.3f,
                moveSpeedMultiplier = 0.87f, noiseRadius = 33f, botPreferredMinRange = 6f, botPreferredMaxRange = 22f, dropWeight = 0.70f,
                bodyColor = new Color(0.38f, 0.28f, 0.20f), barrelLength = 0.86f, barrelWidth = 0.17f
            });

            // 7. Miniguns
            weapons.Add(new WeaponDefinition
            {
                id = "minigun_vulcan", displayName = "Vulcan M134 Minigun", category = WeaponCategory.Minigun,
                fireMode = WeaponFireMode.SpinUpAuto, ammoType = AmmoType.Medium,
                baseDamage = 15f, fireRate = 19.0f, spinUpTime = 0.55f, magazineSize = 180, reloadTime = 4.2f,
                projectileSpeed = 45f, range = 24f, spreadDegrees = 6.0f, structureDamageMultiplier = 1.75f,
                moveSpeedMultiplier = 0.74f, noiseRadius = 38f, botPreferredMinRange = 4f, botPreferredMaxRange = 17f, dropWeight = 0.35f,
                bodyColor = new Color(0.18f, 0.20f, 0.23f), barrelLength = 0.94f, barrelWidth = 0.24f
            });

            // 8. Einzelschussgewehre
            weapons.Add(new WeaponDefinition
            {
                id = "single_sks", displayName = "SKS Classic", category = WeaponCategory.SingleShotRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Medium,
                baseDamage = 36f, fireRate = 4.2f, magazineSize = 12, reloadTime = 1.9f,
                projectileSpeed = 54f, range = 33f, spreadDegrees = 1.5f, moveSpeedMultiplier = 0.96f,
                noiseRadius = 29f, botPreferredMinRange = 8f, botPreferredMaxRange = 26f, dropWeight = 0.95f,
                bodyColor = new Color(0.50f, 0.33f, 0.20f), barrelLength = 0.84f, barrelWidth = 0.13f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "single_fal", displayName = "FAL Battle Rifle", category = WeaponCategory.SingleShotRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Medium,
                baseDamage = 41f, fireRate = 3.6f, magazineSize = 16, reloadTime = 2.1f,
                projectileSpeed = 55f, range = 34f, spreadDegrees = 1.7f, moveSpeedMultiplier = 0.95f,
                noiseRadius = 31f, botPreferredMinRange = 8f, botPreferredMaxRange = 27f, dropWeight = 0.85f,
                bodyColor = new Color(0.25f, 0.26f, 0.26f), barrelLength = 0.86f, barrelWidth = 0.14f
            });

            // 9. DMRs
            weapons.Add(new WeaponDefinition
            {
                id = "dmr_mk14", displayName = "Mk14 EBR", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 46f, fireRate = 3.2f, magazineSize = 10, reloadTime = 2.2f,
                projectileSpeed = 62f, range = 40f, spreadDegrees = 0.9f, moveSpeedMultiplier = 0.93f,
                noiseRadius = 33f, botPreferredMinRange = 11f, botPreferredMaxRange = 32f, dropWeight = 0.70f,
                bodyColor = new Color(0.32f, 0.34f, 0.36f), barrelLength = 0.92f, barrelWidth = 0.14f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "dmr_sr25", displayName = "SR-25 Recon", category = WeaponCategory.DMR,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 50f, fireRate = 2.7f, magazineSize = 10, reloadTime = 2.25f,
                projectileSpeed = 64f, range = 42f, spreadDegrees = 0.6f, moveSpeedMultiplier = 0.92f,
                noiseRadius = 16f, botPreferredMinRange = 12f, botPreferredMaxRange = 34f, dropWeight = 0.60f,
                bodyColor = new Color(0.22f, 0.25f, 0.22f), barrelLength = 0.96f, barrelWidth = 0.14f
            });

            // 10. Scharfschützengewehre
            weapons.Add(new WeaponDefinition
            {
                id = "sniper_awp", displayName = "AWP Bolt-Action", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 92f, fireRate = 0.85f, magazineSize = 5, reloadTime = 2.7f,
                projectileSpeed = 76f, range = 52f, spreadDegrees = 0.2f, knockbackForce = 4.0f,
                moveSpeedMultiplier = 0.88f, noiseRadius = 40f, botPreferredMinRange = 16f, botPreferredMaxRange = 42f, dropWeight = 0.45f,
                bodyColor = new Color(0.25f, 0.42f, 0.26f), barrelLength = 1.06f, barrelWidth = 0.15f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "sniper_barrett", displayName = "Barrett .50 Cal", category = WeaponCategory.SniperRifle,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Heavy,
                baseDamage = 115f, fireRate = 0.65f, magazineSize = 4, reloadTime = 3.2f,
                projectileSpeed = 82f, range = 56f, spreadDegrees = 0.15f, structureDamageMultiplier = 2.5f, knockbackForce = 5.5f,
                moveSpeedMultiplier = 0.82f, noiseRadius = 46f, botPreferredMinRange = 18f, botPreferredMaxRange = 46f, dropWeight = 0.30f,
                bodyColor = new Color(0.20f, 0.21f, 0.24f), barrelLength = 1.15f, barrelWidth = 0.18f
            });

            // 10b. Schrotflinten (Shotguns)
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_pump", displayName = "Pump-Action 12G", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 11.5f, pelletsPerShot = 9, fireRate = 1.05f, magazineSize = 6, reloadTime = 2.3f,
                projectileSpeed = 38f, range = 10.5f, spreadDegrees = 10.5f, knockbackForce = 3.2f,
                moveSpeedMultiplier = 0.96f, noiseRadius = 30f, botPreferredMinRange = 1f, botPreferredMaxRange = 7.5f, dropWeight = 1.15f,
                bodyColor = new Color(0.32f, 0.26f, 0.20f), barrelLength = 0.78f, barrelWidth = 0.17f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_tactical", displayName = "Taktik-Schrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 9.0f, pelletsPerShot = 8, fireRate = 1.85f, magazineSize = 8, reloadTime = 2.4f,
                projectileSpeed = 37f, range = 9.5f, spreadDegrees = 12.5f, knockbackForce = 2.2f,
                moveSpeedMultiplier = 0.98f, noiseRadius = 29f, botPreferredMinRange = 1f, botPreferredMaxRange = 7.0f, dropWeight = 1.10f,
                bodyColor = new Color(0.24f, 0.26f, 0.29f), barrelLength = 0.74f, barrelWidth = 0.18f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "shotgun_double", displayName = "Doppelläufige Schrotflinte", category = WeaponCategory.Shotgun,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Shells,
                baseDamage = 13.0f, pelletsPerShot = 10, fireRate = 2.6f, magazineSize = 2, reloadTime = 2.15f,
                projectileSpeed = 36f, range = 8.0f, spreadDegrees = 14.0f, knockbackForce = 4.2f,
                moveSpeedMultiplier = 0.99f, noiseRadius = 33f, botPreferredMinRange = 0.8f, botPreferredMaxRange = 5.5f, dropWeight = 0.65f,
                bodyColor = new Color(0.48f, 0.30f, 0.18f), barrelLength = 0.68f, barrelWidth = 0.19f
            });

            // 11. Granatenwerfer
            weapons.Add(new WeaponDefinition
            {
                id = "gl_thumper", displayName = "M79 Thumper", category = WeaponCategory.GrenadeLauncher,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Explosive,
                baseDamage = 78f, fireRate = 0.9f, magazineSize = 1, reloadTime = 2.0f,
                projectileSpeed = 20f, range = 20f, spreadDegrees = 2.0f, explosionRadius = 4.2f,
                fuseTime = 1.35f, grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.5f,
                knockbackForce = 6f, moveSpeedMultiplier = 0.92f, noiseRadius = 35f,
                botPreferredMinRange = 7f, botPreferredMaxRange = 18f, dropWeight = 0.45f,
                bodyColor = new Color(0.42f, 0.32f, 0.22f), barrelLength = 0.72f, barrelWidth = 0.20f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "gl_mgl6", displayName = "MGL-6 Rotary", category = WeaponCategory.GrenadeLauncher,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Explosive,
                baseDamage = 62f, fireRate = 2.0f, magazineSize = 6, reloadTime = 3.4f,
                projectileSpeed = 21f, range = 21f, spreadDegrees = 3.2f, explosionRadius = 3.6f,
                fuseTime = 1.25f, grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.2f,
                knockbackForce = 5f, moveSpeedMultiplier = 0.88f, noiseRadius = 36f,
                botPreferredMinRange = 7f, botPreferredMaxRange = 19f, dropWeight = 0.32f,
                bodyColor = new Color(0.24f, 0.26f, 0.28f), barrelLength = 0.76f, barrelWidth = 0.22f
            });

            // 12. Nahkampfwaffen
            weapons.Add(new WeaponDefinition
            {
                id = "melee_knife", displayName = "Kampfmesser", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                baseDamage = 38f, fireRate = 2.6f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.1f, meleeArcDegrees = 90f, knockbackForce = 2.5f,
                moveSpeedMultiplier = 1.12f, noiseRadius = 5f, botPreferredMinRange = 0.5f, botPreferredMaxRange = 2.0f, dropWeight = 0.85f,
                bodyColor = new Color(0.68f, 0.72f, 0.75f), barrelLength = 0.45f, barrelWidth = 0.10f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "melee_katana", displayName = "Taktik-Katana", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                baseDamage = 55f, fireRate = 1.9f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.75f, meleeArcDegrees = 115f, knockbackForce = 3.5f,
                moveSpeedMultiplier = 1.09f, noiseRadius = 6f, botPreferredMinRange = 0.5f, botPreferredMaxRange = 2.5f, dropWeight = 0.65f,
                bodyColor = new Color(0.82f, 0.86f, 0.90f), barrelLength = 0.85f, barrelWidth = 0.08f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "melee_hammer", displayName = "Vorschlaghammer", category = WeaponCategory.Melee,
                fireMode = WeaponFireMode.MeleeSwing, ammoType = AmmoType.None,
                baseDamage = 75f, fireRate = 1.15f, magazineSize = 1, reloadTime = 0.1f,
                range = 2.45f, meleeArcDegrees = 120f, structureDamageMultiplier = 3.5f, knockbackForce = 7.0f,
                moveSpeedMultiplier = 0.96f, noiseRadius = 9f, botPreferredMinRange = 0.5f, botPreferredMaxRange = 2.2f, dropWeight = 0.55f,
                bodyColor = new Color(0.45f, 0.35f, 0.25f), barrelLength = 0.78f, barrelWidth = 0.20f
            });

            // 13. Raketenwerfer
            weapons.Add(new WeaponDefinition
            {
                id = "rl_rpg7", displayName = "RPG-7", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Explosive,
                baseDamage = 105f, fireRate = 0.7f, magazineSize = 1, reloadTime = 2.8f,
                projectileSpeed = 24f, range = 34f, spreadDegrees = 1.0f, explosionRadius = 4.8f,
                structureDamageMultiplier = 3.2f, knockbackForce = 8.0f,
                moveSpeedMultiplier = 0.86f, noiseRadius = 42f, botPreferredMinRange = 8f, botPreferredMaxRange = 24f, dropWeight = 0.35f,
                bodyColor = new Color(0.34f, 0.38f, 0.26f), barrelLength = 0.98f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "rl_at4", displayName = "AT4 High-Velocity", category = WeaponCategory.RocketLauncher,
                fireMode = WeaponFireMode.SemiAuto, ammoType = AmmoType.Explosive,
                baseDamage = 95f, fireRate = 0.85f, magazineSize = 1, reloadTime = 2.4f,
                projectileSpeed = 32f, range = 38f, spreadDegrees = 0.6f, explosionRadius = 4.0f,
                structureDamageMultiplier = 3.0f, knockbackForce = 6.5f,
                moveSpeedMultiplier = 0.88f, noiseRadius = 40f, botPreferredMinRange = 9f, botPreferredMaxRange = 28f, dropWeight = 0.30f,
                bodyColor = new Color(0.28f, 0.34f, 0.24f), barrelLength = 0.96f, barrelWidth = 0.20f
            });

            // 14. Granaten
            weapons.Add(new WeaponDefinition
            {
                id = "nade_frag", displayName = "Splittergranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                baseDamage = 88f, fireRate = 1.3f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 16f, range = 16f, explosionRadius = 4.6f, fuseTime = 1.9f,
                grenadeEffect = GrenadeEffectType.FragExplosion, structureDamageMultiplier = 2.5f,
                knockbackForce = 7.5f, maxStackCount = 4, moveSpeedMultiplier = 1.04f, noiseRadius = 35f,
                botPreferredMinRange = 6f, botPreferredMaxRange = 15f, dropWeight = 1.0f,
                bodyColor = new Color(0.28f, 0.40f, 0.26f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_smoke", displayName = "Rauchgranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.4f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 16f, range = 16f, explosionRadius = 5.5f, fuseTime = 1.2f,
                grenadeEffect = GrenadeEffectType.SmokeCloud, maxStackCount = 4, moveSpeedMultiplier = 1.05f, noiseRadius = 14f,
                botPreferredMinRange = 4f, botPreferredMaxRange = 14f, dropWeight = 0.75f,
                bodyColor = new Color(0.62f, 0.65f, 0.68f), barrelLength = 0.26f, barrelWidth = 0.22f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "nade_shock", displayName = "Schockwellengranate", category = WeaponCategory.Grenade,
                fireMode = WeaponFireMode.ThrowArc, ammoType = AmmoType.Consumable,
                baseDamage = 10f, fireRate = 1.4f, magazineSize = 1, reloadTime = 0.2f,
                projectileSpeed = 17f, range = 16f, explosionRadius = 5.0f, fuseTime = 1.1f,
                grenadeEffect = GrenadeEffectType.ShockwavePush, selfDamageFactor = 0f, knockbackForce = 15.0f,
                maxStackCount = 3, moveSpeedMultiplier = 1.05f, noiseRadius = 26f,
                botPreferredMinRange = 3f, botPreferredMaxRange = 13f, dropWeight = 0.65f,
                bodyColor = new Color(0.28f, 0.65f, 0.92f), barrelLength = 0.26f, barrelWidth = 0.22f
            });

            // 15. Platzierbare Objekte wie Schilde
            weapons.Add(new WeaponDefinition
            {
                id = "place_riotshield", displayName = "Einsatzschild", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.5f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.0f, placeableHP = 260f, placeableWidth = 2.6f, maxStackCount = 3,
                moveSpeedMultiplier = 1.0f, noiseRadius = 8f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.85f,
                bodyColor = new Color(0.20f, 0.50f, 0.82f), barrelLength = 0.34f, barrelWidth = 0.42f
            });
            weapons.Add(new WeaponDefinition
            {
                id = "place_barricade", displayName = "Stahl-Barrikade", category = WeaponCategory.Placeable,
                fireMode = WeaponFireMode.PlaceObject, ammoType = AmmoType.Consumable,
                baseDamage = 0f, fireRate = 1.2f, magazineSize = 1, reloadTime = 0.2f,
                range = 2.2f, placeableHP = 450f, placeableWidth = 3.4f, maxStackCount = 2,
                moveSpeedMultiplier = 0.97f, noiseRadius = 10f, botPreferredMinRange = 2f, botPreferredMaxRange = 25f, dropWeight = 0.55f,
                bodyColor = new Color(0.45f, 0.48f, 0.52f), barrelLength = 0.34f, barrelWidth = 0.46f
            });

            // Heal & Shield Items (100/100 system)
            healItems.Add(new HealItemDefinition
            {
                id = "heal_bandage", displayName = "Verband", healType = HealType.Bandage, rarity = ItemRarity.Common,
                healthRestore = 15f, shieldRestore = 0f, maxHealthCap = 75f, maxShieldCap = 0f,
                castTime = 1.6f, moveSpeedMultiplier = 0.65f, maxStackCount = 10, dropWeight = 1.8f,
                iconColor = new Color(0.94f, 0.94f, 0.92f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_medkit", displayName = "Medikit", healType = HealType.Medkit, rarity = ItemRarity.Uncommon,
                healthRestore = 100f, shieldRestore = 0f, maxHealthCap = 100f, maxShieldCap = 0f,
                castTime = 4.0f, moveSpeedMultiplier = 0.45f, maxStackCount = 3, dropWeight = 0.9f,
                iconColor = new Color(0.90f, 0.25f, 0.25f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_minishield", displayName = "Mini-Schildtrank", healType = HealType.MiniShield, rarity = ItemRarity.Uncommon,
                healthRestore = 0f, shieldRestore = 25f, maxHealthCap = 100f, maxShieldCap = 50f,
                castTime = 1.5f, moveSpeedMultiplier = 0.65f, maxStackCount = 6, dropWeight = 1.6f,
                iconColor = new Color(0.28f, 0.68f, 0.96f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_bigshield", displayName = "Großer Schildtrank", healType = HealType.BigShield, rarity = ItemRarity.Rare,
                healthRestore = 0f, shieldRestore = 50f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 3.0f, moveSpeedMultiplier = 0.50f, maxStackCount = 3, dropWeight = 0.85f,
                iconColor = new Color(0.14f, 0.44f, 0.92f)
            });
            healItems.Add(new HealItemDefinition
            {
                id = "heal_slurp", displayName = "Slurp-Saft", healType = HealType.SlurpJuice, rarity = ItemRarity.Epic,
                healthRestore = 50f, shieldRestore = 50f, maxHealthCap = 100f, maxShieldCap = 100f,
                castTime = 2.4f, moveSpeedMultiplier = 0.58f, maxStackCount = 2, dropWeight = 0.45f,
                iconColor = new Color(0.22f, 0.85f, 0.72f)
            });

            RebuildLookup();
        }
    }
}
