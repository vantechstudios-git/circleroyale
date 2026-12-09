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
        public static Sprite TreeCanopySprite => GetOrCreateTreeCanopy("TreeCanopy_128", 128);
        public static Sprite RockSprite => GetOrCreateRock("Rock_64", 64);
        public static Sprite ShieldPlaceableSprite => GetOrCreateShieldWall("ShieldWall_64", 64);
        public static Sprite HealCrossSprite => GetOrCreateHealIcon("HealCross_32", 32);
        public static Sprite ShieldFlaskSprite => GetOrCreateShieldFlask("ShieldFlask_32", 32);

        public static Sprite GetWeaponIcon(WeaponCategory category)
        {
            string key = $"WeaponIcon_{category}";
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            int w = 64, h = 32;
            Texture2D tex = CreateTex(w, h);
            Color c = Color.white;

            switch (category)
            {
                case WeaponCategory.Pistol:
                case WeaponCategory.HeavyPistol:
                case WeaponCategory.AutoPistol:
                    FillRect(tex, 18, 14, 28, 7, c);
                    FillRect(tex, 18, 5, 8, 12, c);
                    if (category == WeaponCategory.HeavyPistol) FillRect(tex, 44, 15, 6, 5, c);
                    break;

                case WeaponCategory.SMG:
                    FillRect(tex, 14, 14, 34, 8, c);
                    FillRect(tex, 20, 6, 7, 10, c);
                    FillRect(tex, 32, 4, 5, 11, c);
                    break;

                case WeaponCategory.AssaultRifle:
                case WeaponCategory.SingleShotRifle:
                    FillRect(tex, 6, 14, 14, 6, c); // stock
                    FillRect(tex, 18, 14, 24, 8, c);
                    FillRect(tex, 42, 16, 16, 4, c);
                    FillRect(tex, 28, 5, 6, 10, c);
                    break;

                case WeaponCategory.LMG:
                    FillRect(tex, 6, 14, 14, 7, c);
                    FillRect(tex, 18, 13, 28, 9, c);
                    FillRect(tex, 46, 16, 14, 5, c);
                    FillRect(tex, 24, 4, 13, 10, c); // box mag
                    break;

                case WeaponCategory.Minigun:
                    FillRect(tex, 10, 11, 20, 12, c);
                    FillRect(tex, 30, 18, 28, 3, c);
                    FillRect(tex, 30, 13, 28, 3, c);
                    FillRect(tex, 30, 8, 28, 3, c);
                    break;

                case WeaponCategory.DMR:
                case WeaponCategory.SniperRifle:
                    FillRect(tex, 4, 13, 14, 6, c);
                    FillRect(tex, 18, 14, 22, 6, c);
                    FillRect(tex, 40, 15, 22, 3, c);
                    FillRect(tex, 22, 21, 16, 4, c); // scope
                    FillRect(tex, 26, 7, 6, 8, c);
                    break;

                case WeaponCategory.Shotgun:
                    FillRect(tex, 6, 12, 16, 7, c); // stock
                    FillRect(tex, 20, 14, 18, 7, c); // receiver
                    FillRect(tex, 38, 17, 20, 4, c); // barrel
                    FillRect(tex, 36, 12, 16, 4, c); // pump tube
                    break;

                case WeaponCategory.GrenadeLauncher:
                    FillRect(tex, 8, 13, 14, 6, c);
                    FillRect(tex, 22, 10, 16, 12, c); // drum
                    FillRect(tex, 38, 14, 18, 6, c);
                    break;

                case WeaponCategory.RocketLauncher:
                    FillRect(tex, 6, 12, 48, 9, c);
                    FillRect(tex, 4, 10, 6, 13, c);
                    FillRect(tex, 52, 11, 6, 11, c);
                    break;

                case WeaponCategory.Melee:
                    for (int i = 0; i < 24; i++)
                        FillRect(tex, 16 + i, 5 + i, 5, 4, c);
                    FillRect(tex, 13, 12, 12, 3, c);
                    break;

                case WeaponCategory.Grenade:
                    DrawFilledCircle(tex, 32, 14, 9, c);
                    FillRect(tex, 29, 23, 6, 5, c);
                    break;

                case WeaponCategory.Placeable:
                    FillRect(tex, 12, 7, 40, 18, c);
                    FillRect(tex, 24, 11, 16, 8, new Color(0.2f, 0.2f, 0.2f, 0.8f));
                    break;
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            _spriteCache[key] = sp;
            return sp;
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

        private static Sprite GetOrCreateTreeCanopy(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float baseR = size * 0.42f;
            Random.State prev = Random.state;
            Random.InitState(4219);
            Vector2[] lobes = new Vector2[7];
            float[] lobeR = new float[7];
            for (int i = 0; i < 7; i++)
            {
                float ang = i * (Mathf.PI * 2f / 7f);
                lobes[i] = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (baseR * 0.34f);
                lobeR[i] = baseR * Random.Range(0.55f, 0.68f);
            }
            Random.state = prev;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float d = Vector2.Distance(p, center) - baseR * 0.72f;
                    for (int i = 0; i < 7; i++)
                        d = Mathf.Min(d, Vector2.Distance(p, lobes[i]) - lobeR[i]);

                    if (d <= 0.5f)
                    {
                        float shade = Mathf.Clamp01(0.65f + (y / (float)size) * 0.35f - Mathf.Max(0, d + 4f) * 0.03f);
                        float alpha = Mathf.Clamp01(0.8f - d);
                        tex.SetPixel(x, y, new Color(0.18f * shade, 0.48f * shade, 0.22f * shade, alpha));
                    }
                }
            }
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 4.2f);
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
                        float light = 0.75f + (y - center.y) / size * 0.3f;
                        float a = Mathf.Clamp01(edge - dist + 0.5f);
                        tex.SetPixel(x, y, new Color(0.42f * light, 0.44f * light, 0.47f * light, a));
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
            FillRect(tex, 4, 4, size - 8, size - 8, new Color(0.95f, 0.95f, 0.95f));
            FillRect(tex, size / 2 - 3, 7, 6, size - 14, new Color(0.86f, 0.20f, 0.20f));
            FillRect(tex, 7, size / 2 - 3, size - 14, 6, new Color(0.86f, 0.20f, 0.20f));
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _spriteCache[key] = sp;
            return sp;
        }

        private static Sprite GetOrCreateShieldFlask(string key, int size)
        {
            if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            Texture2D tex = CreateTex(size, size);
            DrawFilledCircle(tex, size / 2, size / 2 - 2, 10, Color.white);
            FillRect(tex, size / 2 - 3, size - 10, 6, 7, new Color(0.85f, 0.92f, 1f));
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

        public static AudioClip GetSound(string soundKey)
        {
            if (_audioCache.TryGetValue(soundKey, out var clip) && clip != null) return clip;

            clip = soundKey switch
            {
                "shoot_light" => CreateNoiseBurst("shoot_light", 0.08f, 950f, 0.35f),
                "shoot_heavy" => CreateNoiseBurst("shoot_heavy", 0.16f, 380f, 0.55f),
                "shoot_sniper" => CreateNoiseBurst("shoot_sniper", 0.24f, 260f, 0.7f),
                "explosion" => CreateNoiseBurst("explosion", 0.45f, 110f, 0.85f),
                "hitmarker" => CreateTone("hitmarker", 0.05f, 1450f, 0.25f),
                "chest_open" => CreateChime("chest_open", 0.28f, 520f, 780f, 0.3f),
                "pickup" => CreateChime("pickup", 0.12f, 640f, 920f, 0.25f),
                "heal" => CreateChime("heal", 0.30f, 360f, 540f, 0.22f),
                _ => CreateTone("default", 0.06f, 440f, 0.2f)
            };
            _audioCache[soundKey] = clip;
            return clip;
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
