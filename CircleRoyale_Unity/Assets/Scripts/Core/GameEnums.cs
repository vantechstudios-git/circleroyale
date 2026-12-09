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
        Schwitzer   // Schwer & taktisch, ohne Aimbot
    }

    public enum ItemRarity
    {
        Common,     // Grau
        Uncommon,   // Grün
        Rare,       // Blau
        Epic,       // Lila
        Legendary   // Gold
    }

    public enum HealType
    {
        Bandage,
        Medkit,
        MiniShield,
        BigShield,
        SlurpJuice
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
        ShockwavePush
    }

    public static class RarityUtility
    {
        public static Color GetColor(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => new Color(0.68f, 0.70f, 0.72f),
                ItemRarity.Uncommon => new Color(0.30f, 0.76f, 0.36f),
                ItemRarity.Rare => new Color(0.24f, 0.56f, 0.94f),
                ItemRarity.Epic => new Color(0.64f, 0.32f, 0.88f),
                ItemRarity.Legendary => new Color(0.95f, 0.68f, 0.16f),
                _ => Color.white
            };
        }

        public static string GetGermanName(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => "Gewöhnlich",
                ItemRarity.Uncommon => "Ungewöhnlich",
                ItemRarity.Rare => "Selten",
                ItemRarity.Epic => "Episch",
                ItemRarity.Legendary => "Legendär",
                _ => ""
            };
        }

        public static float GetDamageMultiplier(ItemRarity rarity)
        {
            return rarity switch
            {
                ItemRarity.Common => 1.00f,
                ItemRarity.Uncommon => 1.08f,
                ItemRarity.Rare => 1.16f,
                ItemRarity.Epic => 1.25f,
                ItemRarity.Legendary => 1.35f,
                _ => 1.0f
            };
        }
    }

    public static class GameLayers
    {
        public const int DefaultLayer = 0;
        public const int WallObstacleMask = 1 << 0; // Uses Default layer with Physics2D collider tags/checks
    }
}
