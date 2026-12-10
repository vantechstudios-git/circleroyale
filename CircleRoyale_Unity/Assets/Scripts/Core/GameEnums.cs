using System;
using UnityEngine;

namespace CircleRoyale
{
    public enum WeaponCategory
    {
        Pistol,             // Pistolen
        HeavyPistol,        // Schwere Pistolen
        AutoPistol,         // Autopistolen
        SMG,                // Maschinenpistolen
        AssaultRifle,       // Sturmgewehre
        LMG,                // MGs
        Minigun,            // Miniguns
        SingleShotRifle,    // Einzelschussgewehre
        DMR,                // DMRs
        SniperRifle,        // Scharfschützengewehre
        Shotgun,            // Schrotflinten
        GrenadeLauncher,    // Granatenwerfer
        Melee,              // Nahkampfwaffen
        RocketLauncher,     // Raketenwerfer
        Flamethrower,       // Flammenwerfer
        Grenade,            // Granaten
        Placeable           // Platzierbare Objekte wie Schilde
    }

    public enum WeaponFireMode
    {
        SemiAuto,
        FullAuto,
        Burst,
        SpinUpAuto,
        MeleeSwing,
        ThrowArc,
        PlaceObject
    }

    public enum AmmoType
    {
        None,
        Light,      // Pistols, AutoPistols, SMGs
        Medium,     // ARs, LMGs, Minigun, SingleShot
        Heavy,      // HeavyPistols, DMRs, Snipers
        Shells,     // Shotguns
        Explosive,  // GrenadeLauncher, RocketLauncher
        Consumable  // Grenades, Placeables (uses stack count)
    }

    public enum BotDifficulty
    {
        Entspannt,  // Fortnite-Bot Niveau
        Normal,     // Durchschnittlicher Spieler
        Schwitzer,  // Schwer & taktisch, ohne Aimbot
        Pro,        // Pro-Niveau: Vorhalten, Cover-Peeking, Jiggle-Strafe & Top-Taktik (ohne Cheats)
        Mixed,      // Gemischte KI-Stärken in der Lobby
        Ranked      // KI-Stärke passt sich deinem aktuellen Ranked-Rang an
    }

    public enum TeamMode
    {
        Solo = 1,
        Duo = 2,
        Squad = 4
    }

    public enum ItemRarity
    {
        Common = 0,     // Grau
        Uncommon = 1,   // Blau
        Rare = 2,       // Grün
        Special = 3,    // Gelb
        Mythic = 4,     // Rot
        Epic = 5,       // Lila
        Legendary = 6   // Gold
    }

    public enum HealType
    {
        Bandage,
        Medkit,
        MiniShield,
        BigShield,
        SlurpJuice,
        ChugSplash,
        MedMist,
        ShieldKeg,
        ChugJug,
        OvershieldStim
    }

    public enum SlotItemType
    {
        Empty,
        Weapon,
        Heal
    }

    public enum GameState
    {
        Lobby,
        Generating,
        Playing,
        Victory,
        Defeat
    }

    public enum BotState
    {
        Loot,
        RotateToZone,
        Combat,
        SeekCoverAndHeal,
        InvestigateSound
    }

    public enum GrenadeEffectType
    {
        FragExplosion,
        SmokeCloud,
        ShockwavePush,
        MolotovFire
    }

    public enum WeaponSpecialEffect
    {
        None,
        Burn,
        ChainLightning,
        PiercingLaser,
        Ricochet,
        FrostSlow,
        Lifesteal,
        ClusterBomb,
        Homing,
        FlameStream
    }

    public static class RarityUtility
    {
        public static Color GetColor(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => new Color(0.64f, 0.66f, 0.70f),    // Grau
                ItemRarity.Uncommon => new Color(0.24f, 0.56f, 0.94f),  // Blau
                ItemRarity.Rare => new Color(0.26f, 0.78f, 0.36f),      // Grün
                ItemRarity.Special => new Color(0.96f, 0.84f, 0.18f),   // Gelb
                ItemRarity.Mythic => new Color(0.90f, 0.24f, 0.24f),    // Rot
                ItemRarity.Epic => new Color(0.68f, 0.30f, 0.90f),      // Lila
                ItemRarity.Legendary => new Color(0.97f, 0.98f, 1.00f), // Platin-Weiß
                _ => Color.white
            };
        }

        public static string GetGermanName(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => "Grau",
                ItemRarity.Uncommon => "Blau",
                ItemRarity.Rare => "Grün",
                ItemRarity.Special => "Gelb",
                ItemRarity.Mythic => "Rot",
                ItemRarity.Epic => "Lila",
                ItemRarity.Legendary => "Gold",
                _ => ""
            };
        }

        public static float GetDamageMultiplier(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => 1.00f,
                ItemRarity.Uncommon => 1.06f,
                ItemRarity.Rare => 1.12f,
                ItemRarity.Special => 1.18f,
                ItemRarity.Mythic => 1.25f,
                ItemRarity.Epic => 1.33f,
                ItemRarity.Legendary => 1.42f,
                _ => 1.0f
            };
        }
    }

    public static class GameLayers
    {
        public const int DefaultLayer = 0;
        public const int RockLayer = 8; // Rocks block bullets/movement but not Fog of War vision
        public const int WallObstacleMask = 1 << 0; // Uses Default layer with Physics2D collider tags/checks
    }
}
