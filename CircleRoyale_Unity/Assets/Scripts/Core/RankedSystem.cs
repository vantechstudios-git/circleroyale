using System;
using System.IO;
using UnityEngine;

namespace CircleRoyale
{
    public enum RankedTier
    {
        Holz = 0,
        Eisen = 1,
        Silber = 2,
        Gold = 3,
        Kristall = 4,
        Hoellenstahl = 5,
        Gesegnete = 6
    }

    [Serializable]
    public class RankedSaveData
    {
        public int tierIndex = 0;
        public int points = 0;
        public int rankedMatches = 0;
        public int rankedWins = 0;
        public int rankedKills = 0;
    }

    public static class RankedSystem
    {
        private static RankedSaveData _data;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "ranked_progress.json");

        public static RankedSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static RankedTier CurrentTier => (RankedTier)Mathf.Clamp(Data.tierIndex, 0, 6);

        public static string GetTierDisplayName(RankedTier tier)
        {
            return tier switch
            {
                RankedTier.Holz => "Holz",
                RankedTier.Eisen => "Eisen",
                RankedTier.Silber => "Silber",
                RankedTier.Gold => "Gold",
                RankedTier.Kristall => "Kristall",
                RankedTier.Hoellenstahl => "Höllenstahl",
                RankedTier.Gesegnete => "Gesegnete",
                _ => "Holz"
            };
        }

        public static Color GetTierColor(RankedTier tier)
        {
            return tier switch
            {
                RankedTier.Holz => new Color(0.62f, 0.44f, 0.26f),
                RankedTier.Eisen => new Color(0.68f, 0.72f, 0.76f),
                RankedTier.Silber => new Color(0.84f, 0.88f, 0.94f),
                RankedTier.Gold => new Color(0.96f, 0.76f, 0.22f),
                RankedTier.Kristall => new Color(0.32f, 0.86f, 0.98f),
                RankedTier.Hoellenstahl => new Color(0.92f, 0.28f, 0.22f),
                RankedTier.Gesegnete => new Color(0.96f, 0.62f, 1.00f),
                _ => Color.white
            };
        }

        public static BotDifficulty RollBotDifficultyForCurrentTier()
        {
            return CurrentTier switch
            {
                RankedTier.Holz => BotDifficulty.Entspannt,
                RankedTier.Eisen => UnityEngine.Random.value < 0.5f ? BotDifficulty.Entspannt : BotDifficulty.Normal,
                RankedTier.Silber => UnityEngine.Random.value < 0.55f ? BotDifficulty.Normal : BotDifficulty.Schwitzer,
                RankedTier.Gold => UnityEngine.Random.value < 0.65f ? BotDifficulty.Schwitzer : BotDifficulty.Pro,
                RankedTier.Kristall => UnityEngine.Random.value < 0.40f ? BotDifficulty.Schwitzer : BotDifficulty.Pro,
                RankedTier.Hoellenstahl => BotDifficulty.Pro,
                RankedTier.Gesegnete => BotDifficulty.Pro,
                _ => BotDifficulty.Normal
            };
        }

        public static int ApplyMatchResult(bool victory, int kills, float survivalSeconds)
        {
            var d = Data;
            d.rankedMatches++;
            d.rankedKills += kills;
            if (victory) d.rankedWins++;

            int delta = kills * 3;
            if (survivalSeconds >= 60f) delta += 4;
            if (victory)
                delta += 18;
            else
                delta -= UnityEngine.Random.Range(15, 21);

            int oldTier = d.tierIndex;
            d.points += delta;
            while (d.points >= 100 && d.tierIndex < 6)
            {
                d.points -= 100;
                d.tierIndex++;
            }
            if (d.tierIndex > oldTier)
                SoundLibrary.Play2D("rank_up", 0.65f, 0.0f);
            if (d.tierIndex >= 6) d.points = Mathf.Min(d.points, 100);
            if (d.points < 0) d.points = 0;

            Save();
            return delta;
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<RankedSaveData>(json) ?? new RankedSaveData();
                }
                else
                {
                    _data = new RankedSaveData();
                }
            }
            catch
            {
                _data = new RankedSaveData();
            }
        }

        public static void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RankedSystem Save failed: {e.Message}");
            }
        }
    }
}
