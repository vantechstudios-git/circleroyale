using System.Collections.Generic;
using UnityEngine;

namespace CircleRoyale
{
    /// <summary>
    /// Generates all 2D Sprites, Textures, and synthesized AudioClips purely from C# code.
    /// Zero external PNG/WAV assets required.
    /// </summary>
    public static class ProceduralAssetFactory
    {
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> _audioCache = new Dictionary<string, AudioClip>();

        public static Sprite CircleSprite => GetOrCreateCircle("Circle_64", 64, false, 0f);
        public static Sprite CircleOutlineSprite => GetOrCreateCircle("CircleOutline_64", 64, true, 0.12f);
        public static Sprite SoftGlowSprite => GetOrCreateSoftGlow("SoftGlow_64", 64);
        public static Sprite SquareSprite => GetOrCreateSquare("Square_16", 16);
        public static Sprite ArrowSprite => GetOrCreateArrow("Arrow_32", 32);
        public static Sprite ChestClosedSprite => GetOrCreateChest("ChestClosed", false);
        public static Sprite ChestOpenSprite => GetOrCreateChest("ChestOpen", true);
        public static Sprite TreeTrunkSprite => GetOrCreateCircle("TreeTrunk_32", 32, false, 0f);
        public static Sprite TreeCanopySprite => GetTreeCanopySprite(0);
        public static Sprite CampfireSprite => GetOrCreateCampfire("Campfire_64");
        public static Sprite RockSprite => GetOrCreateRock("Rock_64", 64);
        public static Sprite ShieldPlaceableSprite => GetOrCreateShieldWall("ShieldWall_64", 64);
        public static Sprite HealCrossSprite => GetOrCreateHealIcon("HealCross_32", 32);
        public static Sprite ShieldFlaskSprite => GetOrCreateShieldFlask("ShieldFlask_32", 32);
        public static Sprite BulletSprite => GetOrCreateBullet("Bullet_48x16");
        public static Sprite RocketSprite => GetOrCreateRocket("Rocket_64x24");
        public static Sprite GrenadeSprite => GetOrCreateGrenadeSprite("Grenade_32");
        public static Sprite ShellCasingSprite => GetOrCreateShellCasing("ShellCasing_16x8");
        public static Sprite SparkSprite => GetOrCreateSpark("Spark_24x12");
        public static Sprite HitmarkerSprite => GetOrCreateHitmarker("Hitmarker_64");
        public static Sprite VignetteSprite => GetOrCreateVignette("DamageVignette_128");

        public static Sprite GetWeaponIcon(WeaponCategory category) => GetDetailedWeaponSprite(category, null);

        public static Sprite GetDetailedWeaponSprite(WeaponCategory category, WeaponDefinition def)
        {
            string idPart = def != null ? def.id : category.ToString();
            string key = $"DetailedWeapon_{idPart}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int w = 128, h = 64;
            Texture2D tex = CreateTex(w, h);

            Color primary = def != null ? def.bodyColor : new Color(0.28f, 0.30f, 0.34f);
            Color steel = new Color(0.32f, 0.35f, 0.39f);
            Color steelLight = new Color(0.56f, 0.60f, 0.66f);
            Color steelDark = new Color(0.16f, 0.18f, 0.21f);
            Color wood = new Color(0.52f, 0.33f, 0.18f);
            Color woodDark = new Color(0.36f, 0.22f, 0.11f);
            Color grip = new Color(0.14f, 0.15f, 0.17f);
            Color brass = new Color(0.86f, 0.68f, 0.24f);
            Color glass = new Color(0.35f, 0.78f, 0.96f);

            switch (category)
            {
                case WeaponCategory.Pistol:
                    FillRect(tex, 36, 12, 16, 22, grip); // grip
                    FillRect(tex, 50, 26, 12, 8, steelDark); // trigger guard
                    FillRect(tex, 34, 32, 48, 12, primary); // frame/slide
                    FillRect(tex, 36, 40, 44, 4, steelLight); // slide highlight
                    if (def != null && def.noiseRadius < 12f)
                        FillRect(tex, 82, 34, 24, 9, steelDark); // suppressor
                    break;

                case WeaponCategory.HeavyPistol:
                    FillRect(tex, 30, 10, 16, 24, wood); // wood grip
                    FillRect(tex, 32, 32, 56, 14, primary); // heavy frame
                    FillRect(tex, 48, 34, 16, 10, steelLight); // cylinder/highlight
                    FillRect(tex, 88, 35, 10, 10, steelDark); // compensator
                    break;

                case WeaponCategory.AutoPistol:
                    FillRect(tex, 36, 12, 15, 22, grip);
                    FillRect(tex, 42, 4, 9, 14, steelDark); // extended mag
                    FillRect(tex, 34, 32, 52, 13, primary);
                    FillRect(tex, 64, 35, 20, 4, steelLight); // vented shroud
                    break;

                case WeaponCategory.SMG:
                    FillRect(tex, 18, 28, 16, 10, steelDark); // folded stock
                    FillRect(tex, 34, 28, 46, 14, primary);
                    FillRect(tex, 36, 39, 40, 3, steelLight);
                    FillRect(tex, 38, 14, 12, 15, grip); // pistol grip
                    FillRect(tex, 58, 8, 9, 21, steelDark); // stick mag
                    FillRect(tex, 80, 32, 18, 7, steel); // barrel
                    break;

                case WeaponCategory.AssaultRifle:
                case WeaponCategory.SingleShotRifle:
                    Color stockCol = (def != null && (def.id.Contains("ak") || def.id.Contains("sks"))) ? wood : primary;
                    FillRect(tex, 8, 25, 24, 13, stockCol); // stock
                    FillRect(tex, 32, 28, 42, 14, primary); // receiver
                    FillRect(tex, 36, 39, 34, 3, steelLight); // rail
                    FillRect(tex, 36, 14, 11, 15, grip); // grip
                    if (category == WeaponCategory.AssaultRifle)
                        FillRect(tex, 54, 10, 11, 18, steelDark); // curved mag
                    else
                        FillRect(tex, 54, 20, 12, 8, steelDark); // semi mag
                    FillRect(tex, 74, 30, 22, 10, stockCol == wood ? woodDark : steelDark); // handguard
                    FillRect(tex, 96, 33, 22, 5, steel); // barrel
                    FillRect(tex, 114, 32, 6, 7, steelDark); // muzzle brake
                    break;

                case WeaponCategory.LMG:
                    FillRect(tex, 8, 24, 22, 14, steelDark); // heavy stock
                    FillRect(tex, 30, 26, 48, 16, primary);
                    FillRect(tex, 38, 13, 11, 14, grip);
                    FillRect(tex, 52, 8, 22, 18, new Color(0.24f, 0.30f, 0.22f)); // box mag
                    FillRect(tex, 56, 24, 16, 4, brass); // brass belt
                    FillRect(tex, 78, 30, 32, 9, steel);
                    FillRect(tex, 96, 22, 5, 10, steelDark); // bipod
                    break;

                case WeaponCategory.Minigun:
                    FillRect(tex, 12, 24, 10, 18, steelDark); // rear handle
                    FillRect(tex, 22, 20, 36, 24, primary); // motor housing
                    FillRect(tex, 28, 38, 24, 6, steelLight);
                    FillRect(tex, 58, 36, 56, 4, steel); // barrel 1
                    FillRect(tex, 58, 29, 56, 4, steelLight); // barrel 2
                    FillRect(tex, 58, 22, 56, 4, steel); // barrel 3
                    FillRect(tex, 86, 20, 6, 22, steelDark); // clamp ring
                    FillRect(tex, 106, 20, 6, 22, steelDark); // front ring
                    break;

                case WeaponCategory.DMR:
                case WeaponCategory.SniperRifle:
                    FillRect(tex, 6, 24, 24, 13, primary); // precision stock
                    FillRect(tex, 10, 26, 14, 4, steelDark); // cheek cutout
                    FillRect(tex, 30, 28, 38, 12, primary);
                    FillRect(tex, 36, 15, 10, 14, grip);
                    FillRect(tex, 50, 17, 12, 11, steelDark); // mag
                    FillRect(tex, 68, 32, 50, 5, steelLight); // long barrel
                    FillRect(tex, 114, 30, 8, 9, steelDark); // brake
                    // Scope
                    FillRect(tex, 36, 43, 30, 7, steelDark);
                    FillRect(tex, 32, 42, 6, 9, steel);
                    FillRect(tex, 64, 42, 8, 9, glass);
                    break;

                case WeaponCategory.Shotgun:
                    FillRect(tex, 8, 22, 24, 14, wood); // stock
                    FillRect(tex, 32, 28, 34, 13, primary); // receiver
                    FillRect(tex, 66, 34, 44, 6, steelLight); // top barrel
                    FillRect(tex, 64, 27, 36, 6, woodDark); // pump grip
                    FillRect(tex, 100, 28, 8, 5, steelDark); // tube cap
                    break;

                case WeaponCategory.GrenadeLauncher:
                    FillRect(tex, 10, 26, 22, 12, steelDark);
                    FillRect(tex, 34, 20, 28, 24, primary); // drum
                    FillRect(tex, 38, 24, 8, 16, steelLight);
                    FillRect(tex, 50, 24, 8, 16, steelDark);
                    FillRect(tex, 62, 28, 38, 11, steel);
                    break;

                case WeaponCategory.RocketLauncher:
                    FillRect(tex, 10, 26, 14, 16, steelDark); // exhaust
                    FillRect(tex, 24, 28, 78, 12, primary); // tube
                    FillRect(tex, 34, 38, 60, 3, steelLight);
                    FillRect(tex, 50, 17, 10, 12, grip);
                    FillRect(tex, 102, 26, 16, 16, new Color(0.75f, 0.24f, 0.16f)); // warhead
                    break;

                case WeaponCategory.Flamethrower:
                    FillRect(tex, 10, 26, 18, 12, grip); // rear grip
                    FillRect(tex, 26, 28, 52, 12, primary); // main pipe body
                    FillRect(tex, 32, 10, 32, 18, new Color(0.84f, 0.20f, 0.14f)); // pressurized red fuel tank
                    FillRect(tex, 36, 14, 24, 5, new Color(0.96f, 0.56f, 0.22f)); // tank stripe
                    FillRect(tex, 78, 30, 32, 8, steel); // nozzle barrel
                    FillRect(tex, 106, 27, 8, 13, steelDark); // igniter shroud
                    FillRect(tex, 114, 31, 9, 6, def != null && def.accentColor.a > 0.1f ? def.accentColor : new Color(1f, 0.62f, 0.14f)); // pilot flame
                    break;

                case WeaponCategory.Melee:
                    if (def != null && def.id.Contains("hammer"))
                    {
                        FillRect(tex, 20, 10, 8, 38, wood); // handle
                        FillRect(tex, 10, 40, 36, 16, steel); // head
                        FillRect(tex, 10, 51, 36, 5, steelLight);
                    }
                    else
                    {
                        for (int i = 0; i < 42; i++)
                        {
                            FillRect(tex, 34 + i, 14 + i / 2, 6, 8, steel);
                            FillRect(tex, 34 + i, 20 + i / 2, 4, 3, steelLight);
                        }
                        FillRect(tex, 26, 14, 12, 16, brass); // crossguard
                        FillRect(tex, 18, 10, 12, 8, grip); // hilt
                    }
                    break;

                case WeaponCategory.Grenade:
                    Color bodyCol = primary;
                    DrawFilledCircle(tex, 64, 28, 17, bodyCol);
                    DrawFilledCircle(tex, 60, 32, 9, Color.Lerp(bodyCol, Color.white, 0.25f));
                    FillRect(tex, 58, 43, 12, 9, steelLight);
                    FillRect(tex, 70, 44, 9, 5, brass); // pin
                    break;

                case WeaponCategory.Placeable:
                    FillRect(tex, 26, 10, 76, 44, primary);
                    FillRect(tex, 30, 14, 68, 36, steelDark);
                    FillRect(tex, 34, 18, 60, 28, primary);
                    FillRect(tex, 46, 26, 36, 12, def != null && def.accentColor.a > 0.1f ? def.accentColor : glass);
                    break;
            }

            // Optional sci-fi / elemental energy coils & glowing highlights on creative guns
            if (def != null && def.accentColor.a > 0.1f && category != WeaponCategory.Flamethrower && category != WeaponCategory.Placeable && category != WeaponCategory.Grenade)
            {
                FillRect(tex, 42, 33, 22, 4, def.accentColor);
                FillRect(tex, 74, 34, 14, 3, Color.Lerp(def.accentColor, Color.white, 0.35f));
            }

            ApplyPixelOutline(tex, new Color(0.06f, 0.07f, 0.09f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 86f);
            _spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetHealSprite(HealType type)
        {
            string key = $"DetailedHeal_{type}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int size = 64;
            Texture2D tex = CreateTex(size, size);

            switch (type)
            {
                case HealType.Bandage:
                    DrawFilledCircle(tex, 28, 32, 15, new Color(0.94f, 0.93f, 0.90f));
                    FillRect(tex, 28, 17, 22, 10, new Color(0.86f, 0.85f, 0.80f));
                    FillRect(tex, 24, 29, 8, 6, new Color(0.86f, 0.22f, 0.22f));
                    FillRect(tex, 26, 27, 4, 10, new Color(0.86f, 0.22f, 0.22f));
                    break;

                case HealType.Medkit:
                    FillRect(tex, 22, 46, 20, 6, new Color(0.82f, 0.84f, 0.88f)); // handle
                    FillRect(tex, 10, 14, 44, 32, new Color(0.86f, 0.20f, 0.20f)); // red case
                    FillRect(tex, 10, 40, 44, 6, new Color(0.96f, 0.34f, 0.34f)); // highlight
                    FillRect(tex, 28, 20, 8, 20, Color.white);
                    FillRect(tex, 22, 26, 20, 8, Color.white);
                    break;

                case HealType.MiniShield:
                    DrawFilledCircle(tex, 32, 24, 15, new Color(0.24f, 0.72f, 0.98f));
                    DrawFilledCircle(tex, 28, 27, 6, new Color(0.68f, 0.92f, 1.0f));
                    FillRect(tex, 26, 38, 12, 8, new Color(0.76f, 0.88f, 0.98f)); // neck
                    FillRect(tex, 25, 46, 14, 6, new Color(0.54f, 0.36f, 0.20f)); // cork
                    break;

                case HealType.BigShield:
                    DrawFilledCircle(tex, 32, 25, 19, new Color(0.12f, 0.44f, 0.94f));
                    DrawFilledCircle(tex, 26, 29, 8, new Color(0.45f, 0.78f, 1.0f));
                    FillRect(tex, 25, 42, 14, 8, new Color(0.75f, 0.88f, 1.0f));
                    FillRect(tex, 24, 50, 16, 6, new Color(0.56f, 0.36f, 0.20f));
                    break;

                case HealType.SlurpJuice:
                    FillRect(tex, 18, 12, 28, 36, new Color(0.16f, 0.84f, 0.72f));
                    FillRect(tex, 22, 16, 8, 28, new Color(0.54f, 0.98f, 0.88f));
                    FillRect(tex, 16, 48, 32, 7, new Color(0.30f, 0.34f, 0.40f)); // lid
                    break;

                case HealType.ChugSplash:
                    for (int c = 0; c < 3; c++)
                    {
                        int cx = 12 + c * 14;
                        FillRect(tex, cx, 14, 12, 32, new Color(0.18f, 0.72f, 0.96f));
                        FillRect(tex, cx + 2, 20, 4, 18, new Color(0.65f, 0.94f, 1.0f));
                        FillRect(tex, cx, 46, 12, 4, new Color(0.84f, 0.88f, 0.92f));
                    }
                    break;

                case HealType.MedMist:
                    FillRect(tex, 18, 10, 24, 34, new Color(0.24f, 0.78f, 0.40f));
                    FillRect(tex, 20, 14, 7, 26, new Color(0.58f, 0.96f, 0.66f));
                    FillRect(tex, 23, 44, 14, 6, new Color(0.90f, 0.92f, 0.94f));
                    FillRect(tex, 28, 50, 14, 5, new Color(0.85f, 0.25f, 0.25f)); // nozzle
                    break;

                case HealType.ShieldKeg:
                    FillRect(tex, 14, 10, 36, 42, new Color(0.16f, 0.50f, 0.92f));
                    FillRect(tex, 12, 18, 40, 5, new Color(0.58f, 0.64f, 0.72f)); // metal hoop 1
                    FillRect(tex, 12, 38, 40, 5, new Color(0.58f, 0.64f, 0.72f)); // metal hoop 2
                    DrawFilledCircle(tex, 32, 29, 6, new Color(0.62f, 0.90f, 1f));
                    break;

                case HealType.ChugJug:
                    // Golden Full-Heal Jug
                    FillRect(tex, 14, 10, 36, 36, new Color(0.96f, 0.70f, 0.14f));
                    FillRect(tex, 18, 14, 10, 26, new Color(1.0f, 0.90f, 0.45f));
                    FillRect(tex, 48, 18, 7, 20, new Color(0.84f, 0.56f, 0.10f)); // handle
                    FillRect(tex, 20, 46, 24, 7, new Color(0.32f, 0.85f, 0.98f)); // glowing cap
                    FillRect(tex, 28, 22, 8, 12, Color.white);
                    FillRect(tex, 26, 25, 12, 6, Color.white);
                    break;

                case HealType.OvershieldStim:
                    // Purple/Gold Energy Injector
                    FillRect(tex, 24, 14, 16, 32, new Color(0.64f, 0.26f, 0.94f));
                    FillRect(tex, 27, 18, 5, 24, new Color(0.92f, 0.72f, 1.0f));
                    FillRect(tex, 20, 46, 24, 6, new Color(0.96f, 0.76f, 0.20f)); // gold collar
                    FillRect(tex, 30, 52, 4, 8, new Color(0.84f, 0.88f, 0.94f));  // tip
                    FillRect(tex, 26, 8, 12, 6, new Color(0.96f, 0.76f, 0.20f));  // plunger
                    break;
            }

            ApplyPixelOutline(tex, new Color(0.08f, 0.09f, 0.12f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetAmmoSprite(AmmoType type)
        {
            string key = $"DetailedAmmo_{type}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int size = 48;
            Texture2D tex = CreateTex(size, size);
            Color boxCol = type switch
            {
                AmmoType.Light => new Color(0.86f, 0.70f, 0.22f),
                AmmoType.Medium => new Color(0.28f, 0.62f, 0.34f),
                AmmoType.Heavy => new Color(0.76f, 0.28f, 0.22f),
                AmmoType.Shells => new Color(0.82f, 0.18f, 0.18f),
                AmmoType.Explosive => new Color(0.85f, 0.46f, 0.14f),
                _ => Color.gray
            };

            FillRect(tex, 10, 10, 28, 24, boxCol);
            FillRect(tex, 10, 28, 28, 6, Color.Lerp(boxCol, Color.white, 0.25f));
            // Bullet/shell stripes
            for (int i = 0; i < 3; i++)
                FillRect(tex, 14 + i * 8, 14, 4, 12, new Color(0.92f, 0.82f, 0.38f));

            ApplyPixelOutline(tex, new Color(0.08f, 0.09f, 0.11f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static void ApplyPixelOutline(Texture2D tex, Color outlineColor)
        {
            int w = tex.width, h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = (Color[])src.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    if (src[y * w + x].a > 0.1f) continue;
                    bool neighborOpaque =
                        src[(y - 1) * w + x].a > 0.2f ||
                        src[(y + 1) * w + x].a > 0.2f ||
                        src[y * w + (x - 1)].a > 0.2f ||
                        src[y * w + (x + 1)].a > 0.2f;
                    if (neighborOpaque)
                        dst[y * w + x] = outlineColor;
                }
            }
            tex.SetPixels(dst);
        }

        private static Sprite GetOrCreateCircle(string key, int size, bool outlineOnly, float thicknessRatio)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            float r = size * 0.5f - 1.5f;
            float innerR = outlineOnly ? r * (1f - thicknessRatio) : 0f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alphaOuter = Mathf.Clamp01(r - d + 0.75f);
                    float alphaInner = outlineOnly ? Mathf.Clamp01(d - innerR + 0.75f) : 1f;
                    float a = alphaOuter * alphaInner;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateSoftGlow(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            float r = size * 0.5f;
            Vector2 center = new Vector2(r, r);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, t * t));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateSquare(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateArrow(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                float halfW = (1f - ny) * (size * 0.42f);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - size * 0.5f);
                    bool inside = dx <= halfW && y >= 4;
                    if (inside && y < 10 && dx < 3) inside = false; // subtle notch
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateChest(string key, bool opened)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 48, h = 40;
            Texture2D tex = CreateTex(w, h);
            Color wood = opened ? new Color(0.42f, 0.27f, 0.14f) : new Color(0.58f, 0.37f, 0.18f);
            Color trim = new Color(0.88f, 0.70f, 0.22f);
            Color dark = new Color(0.18f, 0.12f, 0.08f);

            FillRect(tex, 4, 4, 40, 30, dark);
            FillRect(tex, 6, 6, 36, 26, wood);
            FillRect(tex, 6, 17, 36, 4, trim);
            FillRect(tex, 12, 6, 3, 26, trim);
            FillRect(tex, 33, 6, 3, 26, trim);
            FillRect(tex, 21, 14, 6, 9, trim);
            if (opened)
            {
                FillRect(tex, 8, 8, 32, 16, new Color(0.10f, 0.07f, 0.05f));
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
            _spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetTreeCanopySprite(int variant)
        {
            int v = Mathf.Abs(variant) % 4;
            string key = $"TreeCanopy_v{v}_128";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int size = 128;
            Texture2D tex = CreateTex(size, size);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            if (v == 1)
            {
                // Pine / Nadelbaum (star-branched dark evergreen)
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 d = new Vector2(x, y) - center;
                        float ang = Mathf.Atan2(d.y, d.x);
                        float dist = d.magnitude;
                        float spikes = Mathf.Sin(ang * 7f) * 8f + Mathf.Cos(ang * 14f) * 4f;
                        float edge = size * 0.38f + spikes;
                        if (dist <= edge)
                        {
                            float shade = Mathf.Clamp01(0.54f + (1f - dist / edge) * 0.40f + ((y - center.y) / size) * 0.16f);
                            if (dist > edge - 2.4f) shade *= 0.68f; // Crisp foliage rim
                            float a = Mathf.Clamp01(edge - dist + 0.5f);
                            tex.SetPixel(x, y, new Color(0.10f * shade, 0.36f * shade, 0.19f * shade, a));
                        }
                    }
                }
            }
            else
            {
                // Lobed broadleaf canopy: v0=Oak (rich green), v2=Autumn (amber/gold), v3=Birch (bright lime)
                Color baseCol = v switch
                {
                    2 => new Color(0.76f, 0.44f, 0.14f),
                    3 => new Color(0.34f, 0.64f, 0.24f),
                    _ => new Color(0.18f, 0.48f, 0.22f)
                };
                float baseR = size * (v == 3 ? 0.37f : 0.42f);
                int lobeCount = v == 3 ? 5 : 7;
                Random.State prev = Random.state;
                Random.InitState(4219 + v * 137);
                Vector2[] lobes = new Vector2[lobeCount];
                float[] lobeR = new float[lobeCount];
                for (int i = 0; i < lobeCount; i++)
                {
                    float ang = i * (Mathf.PI * 2f / lobeCount);
                    lobes[i] = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (baseR * 0.35f);
                    lobeR[i] = baseR * Random.Range(0.52f, 0.68f);
                }
                Random.state = prev;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 p = new Vector2(x, y);
                        float d = Vector2.Distance(p, center) - baseR * 0.72f;
                        for (int i = 0; i < lobeCount; i++)
                            d = Mathf.Min(d, Vector2.Distance(p, lobes[i]) - lobeR[i]);

                        if (d <= 0.5f)
                        {
                            float rim = d > -2.5f ? 0.74f : 1.0f;
                            float highlight = ((y - center.y) - (x - center.x) * 0.4f) / size * 0.28f;
                            float shade = Mathf.Clamp01((0.68f + (y / (float)size) * 0.32f + highlight - Mathf.Max(0, d + 4f) * 0.025f) * rim);
                            float alpha = Mathf.Clamp01(0.8f - d);
                            tex.SetPixel(x, y, new Color(baseCol.r * shade, baseCol.g * shade, baseCol.b * shade, alpha));
                        }
                    }
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 4.2f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateCampfire(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 64;
            Texture2D tex = CreateTex(s, s);
            // Stone ring
            for (int i = 0; i < 10; i++)
            {
                float ang = i * Mathf.PI * 2f / 10f;
                int sx = Mathf.RoundToInt(32 + Mathf.Cos(ang) * 20);
                int sy = Mathf.RoundToInt(32 + Mathf.Sin(ang) * 20);
                DrawFilledCircle(tex, sx, sy, 5, new Color(0.42f, 0.44f, 0.46f));
            }
            // Logs & Flame
            FillRect(tex, 18, 29, 28, 6, new Color(0.38f, 0.22f, 0.12f));
            FillRect(tex, 29, 18, 6, 28, new Color(0.34f, 0.20f, 0.10f));
            DrawFilledCircle(tex, 32, 32, 11, new Color(0.98f, 0.42f, 0.10f));
            DrawFilledCircle(tex, 32, 33, 6, new Color(1.0f, 0.85f, 0.24f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateRock(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x, y) - center;
                    float angle = Mathf.Atan2(d.y, d.x);
                    float edge = size * 0.38f + Mathf.Sin(angle * 5f) * 3.5f + Mathf.Cos(angle * 3f) * 2.5f;
                    float dist = d.magnitude;
                    if (dist <= edge)
                    {
                        float rim = dist > edge - 2.5f ? 0.62f : 1.0f;
                        float grain = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.16f - 0.08f;
                        float light = Mathf.Clamp01((0.76f + (y - center.y) / size * 0.34f - (x - center.x) / size * 0.15f + grain) * rim);
                        float a = Mathf.Clamp01(edge - dist + 0.5f);
                        tex.SetPixel(x, y, new Color(0.43f * light, 0.45f * light, 0.49f * light, a));
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2.6f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShieldWall(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, 16);
            FillRect(tex, 0, 0, size, 16, new Color(0.15f, 0.22f, 0.30f));
            FillRect(tex, 2, 3, size - 4, 10, new Color(0.28f, 0.62f, 0.92f));
            FillRect(tex, 6, 6, size - 12, 4, new Color(0.65f, 0.88f, 1.0f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, 16), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateHealIcon(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            FillRect(tex, 3, 3, size - 6, size - 6, new Color(0.18f, 0.20f, 0.24f));
            FillRect(tex, 5, 5, size - 10, size - 10, new Color(0.96f, 0.97f, 0.98f));
            FillRect(tex, size / 2 - 3, 7, 6, size - 14, new Color(0.88f, 0.18f, 0.20f));
            FillRect(tex, 7, size / 2 - 3, size - 14, 6, new Color(0.88f, 0.18f, 0.20f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShieldFlask(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            DrawFilledCircle(tex, size / 2, size / 2 - 2, 11, new Color(0.15f, 0.22f, 0.32f));
            DrawFilledCircle(tex, size / 2, size / 2 - 2, 9, Color.white);
            DrawFilledCircle(tex, size / 2 - 3, size / 2 + 1, 3, new Color(1f, 1f, 1f, 0.9f));
            FillRect(tex, size / 2 - 3, size - 10, 6, 7, new Color(0.75f, 0.88f, 1f));
            FillRect(tex, size / 2 - 4, size - 5, 8, 3, new Color(0.42f, 0.52f, 0.65f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Texture2D CreateTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            tex.SetPixels(clear);
            return tex;
        }

        private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            for (int py = Mathf.Max(0, y); py < Mathf.Min(tex.height, y + h); py++)
                for (int px = Mathf.Max(0, x); px < Mathf.Min(tex.width, x + w); px++)
                    tex.SetPixel(px, py, c);
        }

        private static void DrawFilledCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, c);
                }
            }
        }

        private static Sprite GetOrCreateBullet(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 48, h = 16;
            Texture2D tex = CreateTex(w, h);
            float cy = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1); // 0 = tail, 1 = nose tip
                    // Tapered aerodynamic profile: thin tail -> wider mid -> pointed tip
                    float halfHeight = nx < 0.72f
                        ? Mathf.Lerp(1.6f, 5.2f, nx / 0.72f)
                        : Mathf.Lerp(5.2f, 0.4f, (nx - 0.72f) / 0.28f);

                    float dy = Mathf.Abs(y + 0.5f - cy);
                    if (dy <= halfHeight)
                    {
                        float edgeDist = halfHeight - dy;
                        float coreRatio = Mathf.Clamp01(edgeDist / Mathf.Max(1f, halfHeight * 0.65f));
                        float tailAlpha = Mathf.Clamp01(nx * 1.45f + 0.15f);
                        // White-hot core tinted by SpriteRenderer.color at runtime
                        Color c = Color.Lerp(new Color(0.85f, 0.85f, 0.85f, tailAlpha * 0.85f), new Color(1f, 1f, 1f, tailAlpha), coreRatio);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateRocket(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 64, h = 24;
            Texture2D tex = CreateTex(w, h);

            // Stabilizer fins
            FillRect(tex, 6, 3, 12, 18, new Color(0.28f, 0.32f, 0.36f));
            // Olive rocket body
            FillRect(tex, 12, 7, 32, 10, new Color(0.36f, 0.42f, 0.30f));
            FillRect(tex, 14, 13, 28, 3, new Color(0.55f, 0.62f, 0.48f));
            // Tapered red warhead nose
            for (int x = 44; x < 60; x++)
            {
                float t = (x - 44) / 16f;
                int half = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(6f, 1f, t)));
                FillRect(tex, x, 12 - half, 1, half * 2, new Color(0.88f, 0.26f, 0.18f));
            }
            ApplyPixelOutline(tex, new Color(0.08f, 0.08f, 0.10f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 56f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateGrenadeSprite(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 32;
            Texture2D tex = CreateTex(s, s);
            DrawFilledCircle(tex, 16, 14, 9, Color.white);
            DrawFilledCircle(tex, 14, 16, 4, new Color(1f, 1f, 1f, 1f));
            FillRect(tex, 13, 22, 6, 4, new Color(0.75f, 0.78f, 0.82f));
            ApplyPixelOutline(tex, new Color(0.08f, 0.09f, 0.10f, 1f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShellCasing(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 16, h = 8;
            Texture2D tex = CreateTex(w, h);
            FillRect(tex, 2, 2, 12, 4, new Color(0.92f, 0.74f, 0.24f));
            FillRect(tex, 2, 2, 3, 4, new Color(0.68f, 0.50f, 0.16f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateSpark(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = 24, h = 12;
            Texture2D tex = CreateTex(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = Mathf.Abs(y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float a = Mathf.Clamp01(1f - (dx * 0.85f + dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateHitmarker(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 64;
            Texture2D tex = CreateTex(s, s);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - c);
                    float dy = Mathf.Abs(y + 0.5f - c);
                    float distCenter = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distCenter >= 9f && distCenter <= 25f && Mathf.Abs(dx - dy) <= 2.4f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            ApplyPixelOutline(tex, new Color(0f, 0f, 0f, 0.75f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateVignette(string key)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int s = 128;
            Texture2D tex = CreateTex(s, s);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - half) / half;
                    float ny = Mathf.Abs(y + 0.5f - half) / half;
                    float edge = Mathf.Clamp01(Mathf.Max(nx, ny) * 0.65f + Mathf.Sqrt(nx * nx + ny * ny) * 0.35f);
                    float a = Mathf.Pow(Mathf.Clamp01((edge - 0.38f) / 0.62f), 2.0f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            _spriteCache[key] = sp;
            return sp;
        }

        public static AudioClip GetSound(string soundKey)
        {
            return SoundLibrary.GetClip(soundKey);
        }

        private static AudioClip CreateNoiseBurst(string name, float duration, float baseFreq, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 2.2f);
                float tone = Mathf.Sin(2f * Mathf.PI * baseFreq * (1f - t * 0.5f) * (i / (float)sampleRate));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (tone * 0.45f + noise * 0.55f) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTone(string name, float duration, float freq, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = 1f - t;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChime(string name, float duration, float f1, float f2, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(f1, f2, t > 0.45f ? 1f : 0f);
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * gain;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
